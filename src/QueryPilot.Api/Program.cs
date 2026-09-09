using QueryPilot.Api.Extensions;
using QueryPilot.Api.Middleware;
using QueryPilot.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Free-tier hosts (Render, Fly.io, Cloud Run, ...) inject a PORT env var and expect the
// container to bind to it; they terminate TLS in front of the app and forward plain HTTP
// internally. Falls back to 8080 for local/docker-compose use where nothing sets PORT.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://+:{port}");
}

// --- Services ---
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "QueryPilot API",
        Version = "v1",
        Description = "AI-powered natural language to SQL assistant for PostgreSQL, with a safety-validated execution pipeline."
    });
});

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddQueryPilotCors(builder.Configuration);

builder.Services.AddHealthChecks();

var app = builder.Build();

// --- Middleware pipeline ---
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Swagger stays on in all environments (not just Development) - this is a portfolio demo
// API and Render/Fly won't set ASPNETCORE_ENVIRONMENT=Development, so gating it behind
// IsDevelopment() would hide it entirely on the hosted deployment.
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "QueryPilot API v1");
});

app.UseCors("QueryPilotFrontend");

// Only force HTTPS redirection when we're actually terminating TLS ourselves (local/dev).
// On Render/Fly/Cloud Run, PORT is set, the platform's edge already terminated HTTPS, and
// the request reaching this process is plain HTTP by design - redirecting it would either
// loop or break JSON API calls from the frontend.
if (string.IsNullOrWhiteSpace(port))
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program { }

