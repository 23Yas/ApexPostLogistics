[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$SonarToken,

    [string]$SonarHostUrl = "http://localhost:9000",
    [string]$ProjectKey = "apexpost-logistics",
    [string]$ProjectName = "ApexPost Logistics",
    [string]$ProjectVersion = "week6",
    [string]$ResultsDirectory = "artifacts/sonar"
)

$ErrorActionPreference = "Stop"
Set-Location (Split-Path $PSScriptRoot -Parent)

if ([System.IO.Path]::IsPathRooted($ResultsDirectory)) {
    throw "ResultsDirectory must be relative to the repository root so Sonar can resolve coverage reports."
}

$testProjects = @(
    @{ Project = "ApexPost.UnitTests/ApexPost.UnitTests.csproj"; Name = "unit" },
    @{ Project = "ApexPost.IntegrationTests/ApexPost.IntegrationTests.csproj"; Name = "integration" },
    @{ Project = "ApexPost.Specs/ApexPost.Specs.csproj"; Name = "specs" }
)

New-Item -ItemType Directory -Force -Path $ResultsDirectory | Out-Null
$coverageDirectory = Join-Path $ResultsDirectory "coverage"
$openCoverDirectory = Join-Path $ResultsDirectory "opencover"
New-Item -ItemType Directory -Force -Path $coverageDirectory | Out-Null
New-Item -ItemType Directory -Force -Path $openCoverDirectory | Out-Null

$openCoverReportPaths = ($testProjects | ForEach-Object {
    "$($ResultsDirectory -replace '\\','/')/opencover/$($_.Name).opencover.xml"
}) -join ","

# SonarScanner for .NET requires begin -> build -> test -> end. Coverage paths are
# passed to begin; coverlet writes OpenCover during the test step and the reports
# are copied to those deterministic paths before scanner end.
$arguments = @(
    "sonarscanner", "begin",
    "/k:$ProjectKey",
    "/n:$ProjectName",
    "/v:$ProjectVersion",
    "/d:sonar.host.url=$SonarHostUrl",
    "/d:sonar.token=$SonarToken",
    "/d:sonar.cs.opencover.reportsPaths=$openCoverReportPaths",
    "/d:sonar.exclusions=**/bin/**,**/obj/**,**/wwwroot/lib/**,**/Migrations/**,**/*.Designer.cs,**/Generated/**",
    "/d:sonar.coverage.exclusions=**/bin/**,**/obj/**,**/wwwroot/**,ApexPost.Web/**,ApexPost.Courier/**,ApexPost.Courier.Offline/**,ApexPost.Courier.Offline.Console/**,ApexPost.Admin.Client/**,Week7.Blazor.Client/**,ApexPost.Client/**,ApexPost.Client.Console/**"
)

& dotnet @arguments
if ($LASTEXITCODE -ne 0) { throw "SonarScanner begin failed." }

dotnet build ApexPostLogistics.slnx
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

foreach ($testProject in $testProjects) {
    $projectCoverageDirectory = Join-Path $coverageDirectory $testProject.Name
    New-Item -ItemType Directory -Force -Path $projectCoverageDirectory | Out-Null

    dotnet test $testProject.Project --no-build --collect:"XPlat Code Coverage;Format=opencover" --results-directory $projectCoverageDirectory
    if ($LASTEXITCODE -ne 0) { throw "Tests failed for $($testProject.Project)." }

    $generated = Get-ChildItem -Path $projectCoverageDirectory -Recurse -Filter coverage.opencover.xml |
        Select-Object -First 1
    if (-not $generated) {
        throw "OpenCover coverage report was not generated for $($testProject.Project)."
    }

    Copy-Item $generated.FullName (Join-Path $openCoverDirectory "$($testProject.Name).opencover.xml") -Force
}

& dotnet "sonarscanner" "end" "/d:sonar.token=$SonarToken"
if ($LASTEXITCODE -ne 0) { throw "SonarScanner end failed." }

Write-Host "Sonar analysis complete. Open $SonarHostUrl and review the project dashboard/quality gate."
