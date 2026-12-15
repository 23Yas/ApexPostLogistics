using ApexPost.Api;
using ApexPost.Api.Auth;
using ApexPost.Api.Filters;
using ApexPost.Api.Observability;
using ApexPost.Core.Application.Interfaces;
using ApexPost.Core.Application.Services;
using ApexPost.Infrastructure;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Events;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// W3C distributed tracing: every Activity uses the W3C id format, so inbound
// "traceparent"/"tracestate" headers are honoured by ASP.NET Core and outbound
// calls propagate the trace automatically. This makes the ActivitySource spans
// emitted via ApexPostTelemetry joinable by any OpenTelemetry SDK or the
// Application Insights agent with zero extra configuration.
Activity.DefaultIdFormat = ActivityIdFormat.W3C;
Activity.ForceDefaultIdFormat = true;

// Serilog replaces the default logging providers. Minimum levels come from
// configuration ("Serilog:MinimumLevel" and "Serilog:MinimumLevel:Override:*"
// in appsettings*.json); sinks are defined here so file rotation and output
// templates stay consistent across environments.
builder.Host.UseSerilog((context, services, loggerConfiguration) =>
{
    var fileSection = context.Configuration.GetSection("Serilog:File");
    var filePath = fileSection["Path"] ?? "logs/apexpost-.log";
    var retainedFileCountLimit = fileSection.GetValue<int?>("RetainedFileCountLimit") ?? 14;

    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.With(new ApexPostLogEnricher(
            context.HostingEnvironment,
            services))
        // Masks scalar message-template parameters ({Password}, {Token}, {Email}...)
        // whose names match the sensitive-name rules. Runs after the context
        // enricher so enriched properties are covered too.
        .Enrich.With<SensitivePropertyMaskingEnricher>()
        // Masks passwords/tokens/keys/PII on destructured objects before they
        // reach either sink - see SensitiveDataMaskingPolicy for the rules.
        .Destructure.With<SensitiveDataMaskingPolicy>()
        .WriteTo.Console(outputTemplate:
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {CorrelationId} {MachineName} {Environment} {SourceContext}{NewLine}  {Message:lj}{NewLine}{Exception}")
        .WriteTo.File(
            path: filePath,
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: retainedFileCountLimit,
            outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {CorrelationId} {MachineName} {Environment} {SourceContext}{NewLine}  {Message:lj}{NewLine}{Exception}");
});

// Add DbContext
builder.Services.AddDbContext<ApexPostDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ApexPostDb")));

// Register repositories
builder.Services.AddScoped<IShipmentRepository, ShipmentRepository>();
builder.Services.AddScoped<IStaffRepository, EfStaffRepository>();
builder.Services.AddScoped<IProductRepository, EfProductRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Browser clients call this API from a different origin. Configure Cors:AllowedOrigins
// per environment; the development defaults match the Blazor WASM launch profiles.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (builder.Environment.IsDevelopment() && allowedOrigins.Length == 0)
{
    allowedOrigins = ["http://localhost:5225", "https://localhost:7193"];
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorClient", policy =>
    {
        if (allowedOrigins.Length == 0)
        {
            policy.SetIsOriginAllowed(_ => false);
        }
        else
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy.AllowAnyHeader().AllowAnyMethod();
    });
});

// Register services
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ShipmentService>();

// Required by the Serilog enricher to attach correlation/staff/courier ids per request.
builder.Services.AddHttpContextAccessor();

// OpenTelemetry traces/metrics. ASP.NET Core captures requests, HttpClient captures
// outbound dependencies and SqlClient captures SQL calls. ApexPostTelemetry adds the
// custom scans.upload span plus scan-upload counters/histogram. In Development the
// console exporter gives local trace/metric evidence; set OpenTelemetry:OtlpEndpoint
// to export the same signals to an OTLP collector (Jaeger/OTel Collector/App Insights
// gateway) without code changes.
var otlpEndpoint = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(
        serviceName: "ApexPost.Api",
        serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString()))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSqlClientInstrumentation()
            .AddSource(ApexPostTelemetry.InstrumentationName);

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            tracing.AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint));
        }
        else if (builder.Environment.IsDevelopment())
        {
            tracing.AddConsoleExporter();
        }
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddMeter(ApexPostTelemetry.InstrumentationName);

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            metrics.AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint));
        }
        else if (builder.Environment.IsDevelopment())
        {
            metrics.AddConsoleExporter();
        }
    });

// Add controllers - enums serialize as strings to match the courier app contract
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// API versioning: URL-segment style (/api/v1/..., /api/v2/...).
// A custom reader parses the literal "v1"/"v2" path segment so the existing
// route templates and OpenAPI documents keep working unchanged.
builder.Services.AddApiVersioning(options =>
{
    // Standard URL-segment reader: routes use api/v{version:apiVersion}.
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
    options.ReportApiVersions = true; // emits api-supported-versions / api-deprecated-versions
    options.AssumeDefaultVersionWhenUnspecified = false;
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'V";
    options.SubstituteApiVersionInUrl = true;
});

// Add JWT Bearer authentication. Signing key/issuer/audience come from configuration
// or User Secrets - never committed. A well-known dev key is used only in Development.
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrEmpty(jwtKey))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Jwt:Key must be configured outside Development (use User Secrets or environment variables).");
    }
    jwtKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
}
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
if (string.IsNullOrEmpty(jwtIssuer)) jwtIssuer = "apexpost-dev";
var jwtAudience = builder.Configuration["Jwt:Audience"];
if (string.IsNullOrEmpty(jwtAudience)) jwtAudience = "apexpost-courier";

builder.Services.AddSingleton(new JwtTokenService(jwtKey, jwtIssuer, jwtAudience));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                // WriteAsJsonAsync would force application/json; serialize manually so the
                // response keeps the RFC 7807 application/problem+json content type.
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new ProblemDetails
                {
                    Title = "Unauthorized",
                    Detail = "Missing, invalid or expired bearer token",
                    Status = StatusCodes.Status401Unauthorized
                }, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new ProblemDetails
                {
                    Title = "Forbidden",
                    Detail = "The authenticated user does not have the required role",
                    Status = StatusCodes.Status403Forbidden
                }, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            }
        };
    });

builder.Services.AddAuthorization();

// Partner API key filter for the v2 partner endpoints
builder.Services.AddScoped<PartnerApiKeyFilter>();

// Built-in OpenAPI generator (single generator - Swagger UI only renders it).
// Two named documents; the transformer filters each to its own /api/v{n} routes.
builder.Services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer<ApexPostOpenApiTransformer>();
});
builder.Services.AddOpenApi("v2", options =>
{
    options.AddDocumentTransformer<ApexPostOpenApiTransformer>();
});

// Swagger UI hosts the interactive docs; it reads the built-in OpenAPI documents.
builder.Services.AddEndpointsApiExplorer();

// Add global exception handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IWebHostEnvironment>(builder.Environment);

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi("/openapi/{documentName}.json");
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1 (deprecated)");
        options.SwaggerEndpoint("/openapi/v2.json", "v2");
        options.RoutePrefix = "swagger";
    });
}
else
{
    app.UseHsts();
}

app.UseExceptionHandler();

// Structured request logging: one event per request with method, path (query
// string excluded so PII in query params is never logged), status code and
// elapsed time. The minimum level is config-driven via Serilog:RequestLogging.
var requestLoggingLevel = ParseLogLevel(
    builder.Configuration["Serilog:RequestLogging:MinimumLevel"], LogEventLevel.Information);
app.UseSerilogRequestLogging(options =>
{
    options.IncludeQueryInRequestPath = false;
    options.GetLevel = (httpContext, elapsed, ex) =>
        ex is not null ? LogEventLevel.Error : requestLoggingLevel;
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("CorrelationId", httpContext.TraceIdentifier);
        // Safe identifiers only; never log emails, names, tokens or bodies.
        var staffId = httpContext.User.FindFirst("staffId")?.Value;
        if (!string.IsNullOrEmpty(staffId)) diagnosticContext.Set("StaffId", staffId);
        var courierId = httpContext.User.FindFirst("courierId")?.Value;
        if (!string.IsNullOrEmpty(courierId)) diagnosticContext.Set("CourierId", courierId);
        diagnosticContext.Set("PartnerApiKeyPresent",
            !string.IsNullOrEmpty(httpContext.Request.Headers["X-Api-Key"].FirstOrDefault()));
    };
});

app.UseHttpsRedirection();
app.UseCors("BlazorClient");

// Baseline browser hardening for API responses. Swagger UI needs a functional
// CSP, so the strict API policy is only applied outside documentation paths.
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        var isDocumentation = context.Request.Path.StartsWithSegments("/swagger")
            || context.Request.Path.StartsWithSegments("/openapi");
        context.Response.Headers["Content-Security-Policy"] = isDocumentation
            ? "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; object-src 'none'; frame-ancestors 'none'; base-uri 'self'"
            : "default-src 'none'; frame-ancestors 'none'; base-uri 'none'";
        return Task.CompletedTask;
    });

    await next();
});

// Echo the correlation id back to callers so support tickets and client logs
// can be joined to server-side traces (the id is the W3C trace id when present).
app.Use(async (context, next) =>
{
    var correlationId = Activity.Current?.TraceId.ToString();
    if (string.IsNullOrEmpty(correlationId) || correlationId == "00000000000000000000000000000000")
    {
        correlationId = context.TraceIdentifier;
    }
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    await next();
});

// RFC 8594 Sunset header on deprecated v1 responses so clients see the removal date.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/v1", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers["Sunset"] = "Sat, 15 May 2027 00:00:00 GMT";
    }
    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

app.MapControllers();

// Development-only token issuer so couriers can obtain a JWT without an external IdP.
// Never enabled outside Development.
if (app.Environment.IsDevelopment())
{
    app.MapPost("/dev/token", (DevTokenRequest? request, JwtTokenService jwtTokenService) =>
    {
        var courierId = request?.CourierId ?? "courier-001";
        var role = string.Equals(request?.Role, "Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "Courier";

        var claims = new[]
        {
            new Claim("courierId", courierId),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Sub, courierId)
        };

        return Results.Ok(new
        {
            token = jwtTokenService.CreateToken(claims, TimeSpan.FromHours(8)),
            courierId,
            role
        });
    });
}

app.Run();

static LogEventLevel ParseLogLevel(string? value, LogEventLevel fallback) =>
    Enum.TryParse<LogEventLevel>(value, ignoreCase: true, out var level) ? level : fallback;

public sealed class DevTokenRequest
{
    public string? CourierId { get; set; }
    public string? Role { get; set; }
}

public partial class Program { }
