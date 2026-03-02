using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ELSO.Modernized.Data;
using ELSO.Modernized.Data.Repositories;
using ELSO.Modernized.Services;
using ELSO.Modernized.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ELSODbContext>(opts =>
    opts.UseSqlServer(builder.Configuration.GetConnectionString("ELSOContext")));
builder.Services.AddScoped<UnitOfWork>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IPersonService, PersonService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews()
    .AddJsonOptions(opts => opts.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

var app = builder.Build();

// STIG-compliant security headers
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["Strict-Transport-Security"] = "max-age=31536000";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'";
    await next();
});

app.MapControllers();
app.Run();

public partial class Program { } // needed for WebApplicationFactory in tests
