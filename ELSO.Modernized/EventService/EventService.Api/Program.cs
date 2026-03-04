using Microsoft.EntityFrameworkCore;
using EventService.Data;
using EventService.Data.Repositories;
using EventService.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Services
// ---------------------------------------------------------------------------

// EF Core – SQL Server (connection string from configuration)
builder.Services.AddDbContext<EventServiceDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("EventServiceDb"),
        sqlOptions =>
        {
            sqlOptions.CommandTimeout(30);
            sqlOptions.MigrationsAssembly("EventService.Data");
        }));

// Dependency Injection
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IEventService, EventServiceImpl>();

// Controllers
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition =
            System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "EventService API",
        Version = "v1",
        Description = "Modernized EventService microservice – vertical-slice extraction from legacy ELSO."
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Health Checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<EventServiceDbContext>("sql-server");

// HSTS
builder.Services.AddHsts(options =>
{
    options.Preload = true;
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(365);
});

var app = builder.Build();

// ---------------------------------------------------------------------------
// Middleware pipeline
// ---------------------------------------------------------------------------

// STIG Compliance – Security headers middleware
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("Content-Security-Policy", "default-src 'self'");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
    context.Response.Headers.Append("X-Permitted-Cross-Domain-Policies", "none");
    context.Response.Headers.Append("Cache-Control", "no-store");
    context.Response.Headers.Append("Pragma", "no-cache");
    await next();
});

// STIG Compliance – Audit request logging
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>()
                        .CreateLogger("AuditLog");
    var startTime = DateTime.UtcNow;

    await next();

    var elapsed = DateTime.UtcNow - startTime;
    logger.LogInformation(
        "Audit: {Method} {Path} {StatusCode} {Elapsed}ms {IP} {User}",
        context.Request.Method,
        context.Request.Path,
        context.Response.StatusCode,
        elapsed.TotalMilliseconds,
        context.Connection.RemoteIpAddress,
        context.User?.Identity?.Name ?? "anonymous");
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "EventService API v1");
    });
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Make the Program class accessible for integration tests (WebApplicationFactory)
public partial class Program { }
