using FluentValidation;
using FluentValidation.AspNetCore;
using AspNetCoreRateLimit;
using QuestPDF.Infrastructure;
using socihr_backend.Startup;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args });

builder.Configuration.Sources.Clear();
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables();

QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.EnableDebugging = builder.Environment.IsDevelopment();

builder.Services.AddSociHrDatabase(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        opts.JsonSerializerOptions.DictionaryKeyPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddFluentValidationAutoValidation();

builder.Services.AddSociHrAuthentication(builder.Configuration);
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
builder.Services.AddMemoryCache();
builder.Services.AddSociHrRateLimiting(builder.Configuration);
builder.Services.AddSociHrCors();

var app = builder.Build();

app.UseProxyHeadersIfConfigured();
await app.PrepareDatabaseAsync(args);

app.UseUnhandledExceptionHandler();
app.UseCors("AllowFrontend");
app.UseResponseCompression();
app.UseIpRateLimiting();
app.UseStaticFilesWithCaching();
app.UseAuthentication();
app.UseAuthorization();
app.UseTwoFactorGate();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

app.ProcessLogoInDevelopment();

app.MapFallbackToFile("index.html");

app.Run();
