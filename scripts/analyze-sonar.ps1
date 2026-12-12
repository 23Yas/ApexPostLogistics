[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$SonarToken,

    [string]$SonarHostUrl = "http://localhost:9000",
    [string]$ResultsDirectory = "artifacts/sonar"
)

$ErrorActionPreference = "Stop"
Set-Location (Split-Path $PSScriptRoot -Parent)

New-Item -ItemType Directory -Force -Path $ResultsDirectory | Out-Null
$coverageDirectory = Join-Path $ResultsDirectory "coverage"
New-Item -ItemType Directory -Force -Path $coverageDirectory | Out-Null
$openCoverReport = Join-Path $ResultsDirectory "coverage.opencover.xml"

# SonarScanner for .NET requires begin -> build -> test -> end. Coverage is
# collected during the test step and converted to OpenCover before scanner end.
$arguments = @(
    "sonarscanner", "begin",
    "/k:apexpost-logistics",
    "/n:ApexPost Logistics",
    "/v:week6",
    "/d:sonar.host.url=$SonarHostUrl",
    "/d:sonar.token=$SonarToken",
    "/d:sonar.cs.opencover.reportsPaths=$openCoverReport"
)

& dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw "SonarScanner begin failed." }

dotnet build ApexPostLogistics.slnx --no-restore
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

foreach ($project in @(
    "ApexPost.UnitTests/ApexPost.UnitTests.csproj",
    "ApexPost.IntegrationTests/ApexPost.IntegrationTests.csproj",
    "ApexPost.Specs/ApexPost.Specs.csproj"))
{
    dotnet test $project --no-build --collect:"XPlat Code Coverage" --results-directory $coverageDirectory
    if ($LASTEXITCODE -ne 0) { throw "Tests failed for $project." }
}

$reportGenerator = Get-Command reportgenerator -ErrorAction SilentlyContinue
if (-not $reportGenerator) {
    throw "Install the ReportGenerator global tool first: dotnet tool install --global dotnet-reportgenerator-globaltool"
}

$coberturaFiles = Get-ChildItem -Path $coverageDirectory -Recurse -Filter coverage.cobertura.xml |
    ForEach-Object { $_.FullName }

if (-not $coberturaFiles) {
    throw "No Cobertura coverage reports were found under $coverageDirectory."
}

Write-Host "Converting coverage to OpenCover for SonarQube..."
& reportgenerator `
    "-reports:$($coberturaFiles -join ';')" `
    "-targetdir:$ResultsDirectory" `
    "-reporttypes:OpenCover" `
    "-assemblyfilters:+ApexPost.*"
if ($LASTEXITCODE -ne 0) { throw "Coverage conversion failed." }

if (-not (Test-Path $openCoverReport)) {
    $generated = Get-ChildItem -Path $ResultsDirectory -Recurse -Filter *.xml |
        Where-Object { $_.Name -match 'OpenCover|opencover' } |
        Select-Object -First 1
    if ($generated) { $openCoverReport = $generated.FullName }
}

if (-not (Test-Path $openCoverReport)) {
    throw "OpenCover report was not generated under $ResultsDirectory."
}

& dotnet "sonarscanner" "end" "/d:sonar.token=$SonarToken"
if ($LASTEXITCODE -ne 0) { throw "SonarScanner end failed." }

Write-Host "Sonar analysis complete. Open $SonarHostUrl and review the project dashboard/quality gate."
