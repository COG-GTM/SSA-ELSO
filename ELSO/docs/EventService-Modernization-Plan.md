# EventService Modernization Plan

## Extracting and Containerizing the EventService Microservice from the ELSO Monolith

| Field             | Value                                      |
|-------------------|--------------------------------------------|
| **Author**        | SSA Platform Engineering                   |
| **Status**        | Draft                                      |
| **Last Updated**  | 2026-03-04                                 |
| **Target Runtime**| .NET 8 LTS (Linux container)               |

---

## Table of Contents

1. [Executive Summary](#1-executive-summary)
2. [Scope Definition](#2-scope-definition)
3. [Framework Upgrades](#3-framework-upgrades)
4. [Containerization Plan](#4-containerization-plan)
5. [STIG Compliance](#5-stig-compliance)
6. [Migration Steps (Phased)](#6-migration-steps-phased)
7. [Risk Register](#7-risk-register)
8. [Success Criteria](#8-success-criteria)

---

## 1. Executive Summary

### Why EventService First?

The EventService is the **cleanest, most self-contained service** in the ELSO codebase and the ideal first candidate for extraction into a standalone microservice. Its key characteristics make it uniquely suited for a pilot modernization effort:

- **Single external dependency**: EventService talks to **SQL Server only** through the `UnitOfWork` -> `EventRepository` -> `dELSO3AEntities` chain. It has **no dependency on Active Directory**, the **Global Address List (GAL) REST API**, or any other external service.
- **Well-defined API surface**: The read-only Web API endpoints in `EventsController` (`Get`, `Get(id)`, `PastEvents`, `UpcomingMeetings`, `GetAttendees`, `GetAllAttendees`, `GetRegisterees`, `GetAllRegisterees`) exclusively use `EventService` -- no cross-service calls to `PersonService` or `UserService` are required for these endpoints.
- **No Windows-specific dependencies**: Unlike `PersonService` (which uses `System.DirectoryServices` for Active Directory lookups), EventService can run on Linux without modification.
- **Small blast radius**: Extracting EventService does not touch authentication, user resolution, or any of the complex GAL/AD integration logic, minimizing risk.

### Current State vs. Target State

| Dimension              | Current State                                             | Target State                                                  |
|------------------------|-----------------------------------------------------------|---------------------------------------------------------------|
| **Runtime**            | .NET Framework 4.5.2 (EOL April 2022)                    | .NET 8 LTS (cross-platform, supported through Nov 2026)       |
| **Web Framework**      | ASP.NET Web API 5.2.3 (System.Web pipeline)               | ASP.NET Core 8 Minimal APIs or Controllers                    |
| **ORM**                | Entity Framework 6.1.3 (Database-First EDMX via `dELSO3AEntities`) | EF Core 8 (Code-First with migrations)                |
| **JSON Serialization** | Newtonsoft.Json 6.0.4                                     | System.Text.Json (built-in) or Newtonsoft.Json 13.x           |
| **Test Framework**     | MSTest v1 (VS QualityTools UnitTestFramework)             | MSTest v3 or xUnit with .NET 8 SDK test runner                |
| **Hosting**            | IIS on Windows Server with Windows Authentication          | Linux container on Kestrel behind a reverse proxy              |
| **Configuration**      | `Web.config` XML with hardcoded connection strings         | Environment variables / Kubernetes Secrets / Vault             |
| **Observability**      | Application Insights 2.0 (legacy SDK)                     | OpenTelemetry or modern Application Insights SDK               |
| **Deployment**         | Manual IIS deployment                                     | CI/CD pipeline with container image scanning                   |

---

## 2. Scope Definition

### Files IN Scope

The following files constitute the complete EventService dependency graph and will be ported to the new microservice:

#### Service Layer

| File                                          | Purpose                                                   |
|-----------------------------------------------|-----------------------------------------------------------|
| `ELSO/ELSO.Services/EventService.cs`          | Business logic: event CRUD, sign-in, registration, queries |
| `ELSO/ELSO.Services/IEventService.cs`         | Service interface contract                                |

#### Data Access Layer

| File                                              | Purpose                                                       |
|---------------------------------------------------|---------------------------------------------------------------|
| `ELSO/ELSO.Data/Repositories/EventRepository.cs`  | Event-specific queries (GetAllEvents, GetAttendees, SignIn, etc.) |
| `ELSO/ELSO.Data/Repositories/UnitOfWork.cs`        | Repository aggregator; wraps `dELSO3AEntities` context        |
| `ELSO/ELSO.Data/Repositories/Repository.cs`        | Generic base repository (`Get`, `Insert`, `Update`, `Delete`)  |

#### Domain Model (Entity Classes)

| File                                  | DB Table                  | Purpose                                  |
|---------------------------------------|---------------------------|------------------------------------------|
| `ELSO/ELSO.Model/Event.cs`           | `EVNT`                    | Meeting/event entity                     |
| `ELSO/ELSO.Model/Person.cs`          | `PRSN`                    | Person entity (read-only for EventService) |
| `ELSO/ELSO.Model/Attendance.cs`      | `PRSRPRTCPN`              | Sign-in record                           |
| `ELSO/ELSO.Model/Registration.cs`    | `PRERASGNT`               | Pre-registration record                  |
| `ELSO/ELSO.Model/Session.cs`         | `RCURPATRN_SESN`          | Session occurrence                       |
| `ELSO/ELSO.Model/Pattern.cs`         | `RCURPATRN`               | Recurrence pattern                       |
| `ELSO/ELSO.Model/PatternType.cs`     | `RCURPATRN_TYP_REF`       | Pattern type reference                   |
| `ELSO/ELSO.Model/Role.cs`            | `PRSN_ROLE_CD_REF`        | Role codes (organizer, attendee)         |
| `ELSO/ELSO.Model/EventMaxCount.cs`   | `EVNT_PRSN_ROLE_MAX_CNT`  | Max headcount per role per event         |
| `ELSO/ELSO.Model/EventType.cs`       | `EVNT_TYP_CD_REF`         | Event category reference                 |
| `ELSO/ELSO.Model/BaseEntity.cs`      | _(abstract base)_         | Shared base class for all entities       |

#### API Layer (Read-Only Endpoints)

| File                                                  | Endpoints in Scope                                                     |
|-------------------------------------------------------|------------------------------------------------------------------------|
| `ELSO/ELSO.Web/Controllers/EventsController.cs`       | `GET /api/Events` -- All events                                        |
|                                                        | `GET /api/Events/{id}` -- Single event by ID                           |
|                                                        | `GET /api/Events/PastEvents` -- Past events                            |
|                                                        | `GET /api/Events/UpcomingMeetings` -- Upcoming meetings (next 21 days) |
|                                                        | `GET /api/Events/GetAttendees?id=` -- Attendees (participants only)    |
|                                                        | `GET /api/Events/GetAllAttendees?id=` -- All attendees (incl. moderators) |
|                                                        | `GET /api/Events/GetRegisterees?id=` -- Registrants (participants only) |
|                                                        | `GET /api/Events/GetAllRegisterees?id=` -- All registrants             |

#### ViewModels (for API response shaping)

| File                                              | Purpose                           |
|---------------------------------------------------|-----------------------------------|
| `ELSO/ELSO.Web/ViewModel/EventViewModel.cs`       | DTO for event API responses       |
| `ELSO/ELSO.Web/ViewModel/PersonViewModel.cs`      | DTO for attendee/registrant lists |

### Files Explicitly OUT of Scope

These files have dependencies on Active Directory, GAL, or other services and must **not** be included in the EventService microservice:

| File / Area                                    | Reason for Exclusion                                       |
|------------------------------------------------|------------------------------------------------------------|
| `ELSO.Services/PersonService.cs`               | GAL REST API + Active Directory integration                |
| `ELSO.Services/IPersonService.cs`              | Interface for PersonService                                |
| `ELSO.Services/UserService.cs`                 | AD group membership checks (`System.DirectoryServices`)    |
| `ELSO.Services/IUserService.cs`                | Interface for UserService                                  |
| `ELSO.Services/LKUPService.cs`                 | Lookup/reference data (used by event creation, not reads)  |
| `ELSO.Data/Repositories/PersonRepository.cs`   | Contains `GetFromGAL()` HTTP call to GAL service           |
| `ELSO.Web/Controllers/EventController.cs`      | MVC controller serving Razor views (not API)               |
| `ELSO.Web/Controllers/PeopleController.cs`     | Person CRUD MVC views                                      |
| `ELSO.Web/Controllers/PeopleAPIController.cs`  | Person lookup API (GAL/AD dependent)                       |
| `ELSO.Web/Views/**`                            | All Razor views (server-rendered HTML)                     |
| `ELSO.Web/Scripts/**`                          | AngularJS, jQuery, client-side JS                          |
| All AD/GAL integration code                    | Windows-specific, not needed for event queries             |

### Write Endpoints -- Deferred Decision

The following write endpoints in `EventsController` use `PersonService` and `LKUPService` in addition to `EventService`:

| Endpoint                     | Additional Dependencies                    | Recommendation            |
|------------------------------|-------------------------------------------|---------------------------|
| `POST /api/Events`           | `PersonService`, `LKUPService`            | Defer to Phase 2+         |
| `POST /api/` (AddOrganizer)  | `PersonService`                           | Defer to Phase 2+         |
| `PUT /api/Events/{id}`       | Empty stub (not implemented)              | Remove dead code           |

These endpoints require cross-service coordination and should be migrated only after the person-resolution dependency is addressed (e.g., via an internal API call to the monolith or a shared user-resolution service).

---

## 3. Framework Upgrades

### 3.1 .NET Framework 4.5.2 -> .NET 8 LTS

| Aspect                  | Details                                                                                    |
|-------------------------|--------------------------------------------------------------------------------------------|
| **Migration Tool**      | Use `dotnet tool install -g try-convert` and the .NET Upgrade Assistant                    |
| **Project Format**      | Convert from legacy `.csproj` (MSBuild with `packages.config`) to SDK-style `.csproj`      |
| **Target Framework**    | `<TargetFramework>net8.0</TargetFramework>`                                                |
| **API Compatibility**   | Review `Microsoft.Windows.Compatibility` NuGet for any needed shims (unlikely for EventService) |
| **Breaking Changes**    | `System.Web` namespace is not available; all HTTP pipeline code must use ASP.NET Core middleware |

**Key Action Items:**
1. Create a new solution with SDK-style projects: `EventService.Api`, `EventService.Core`, `EventService.Data`, `EventService.Model`
2. Do **not** attempt an in-place upgrade of the existing `.csproj` files -- create fresh projects and port code
3. Remove all `System.Web` references; replace with `Microsoft.AspNetCore.*` equivalents

### 3.2 ASP.NET Web API 5.2.3 -> ASP.NET Core 8 Controllers

| Current Pattern                                  | New Pattern                                              |
|--------------------------------------------------|----------------------------------------------------------|
| `ApiController` base class                       | `ControllerBase` with `[ApiController]` attribute        |
| `Request.CreateResponse(HttpStatusCode, object)` | `Ok(object)`, `NotFound()`, `BadRequest()` action results|
| `Request.CreateErrorResponse(code, message)`     | `Problem(detail, statusCode)` or custom error middleware  |
| `RouteConfig.cs` + `WebApiConfig.cs`             | `builder.MapControllers()` or Minimal API `MapGet()`      |
| `Global.asax.cs` Application_Start               | `Program.cs` with `WebApplication.CreateBuilder()`        |
| JSON via `GlobalConfiguration` formatter settings | `builder.Services.AddControllers().AddJsonOptions()`      |

**Example new controller structure:**

```csharp
[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _service;

    public EventsController(IEventService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        var events = _service.GetAll()
            .Select(EventViewModel.CreateViewModel)
            .OrderByDescending(e => e.StartDate);

        return Ok(new { data = events });
    }
}
```

**Key Changes:**
- Use **constructor injection** via ASP.NET Core DI (replace `new EventService()` direct instantiation)
- Register services in `Program.cs`: `builder.Services.AddScoped<IEventService, EventService>()`
- Use `[ProducesResponseType]` attributes for OpenAPI/Swagger documentation

### 3.3 Entity Framework 6.1.3 (Database-First EDMX) -> EF Core 8 (Code-First)

| Current Pattern                                          | New Pattern                                              |
|----------------------------------------------------------|----------------------------------------------------------|
| `ELSO3A.edmx` + T4 templates (`ELSO3A.tt`, `ELSO3A.Context.tt`) | Code-First entity classes with Fluent API configuration |
| `dELSO3AEntities` (ObjectContext / DbContext from EDMX)  | Custom `EventServiceDbContext : DbContext`                |
| `System.Data.Entity` namespace                           | `Microsoft.EntityFrameworkCore` namespace                 |
| `DbSet<T>.SqlQuery()` for raw SQL                        | `DbSet<T>.FromSqlRaw()` or `FromSqlInterpolated()`       |
| `Include()` with string paths                            | `Include()` with lambda expressions (strongly typed)      |
| `context.Entry(entity).State = EntityState.Modified`     | Same pattern, but via `Microsoft.EntityFrameworkCore`     |
| Connection string in `Web.config` XML                    | Connection string via `IConfiguration` / env vars         |

**Migration Steps:**
1. **Scaffold from existing database**: `dotnet ef dbcontext scaffold "Server=...;Database=..." Microsoft.EntityFrameworkCore.SqlServer -o Models --context EventServiceDbContext`
2. **Review and clean up** scaffolded entities against the existing hand-authored model classes (`Event.cs`, `Person.cs`, etc.)
3. **Create Fluent API configurations** in `IEntityTypeConfiguration<T>` classes to map entity properties to the existing legacy column names (e.g., `EVNT_UID`, `FNM`, `PHNNUM`)
4. **Switch to Code-First migrations**: `dotnet ef migrations add InitialCreate` (baseline migration matching existing schema)
5. **Remove all EDMX artifacts**: `ELSO3A.edmx`, `ELSO3A.edmx.diagram`, `ELSO3A.tt`, `ELSO3A.Context.tt`, `ELSO3A.cs`, `ELSO3A.Context.cs`, `ELSO3A.Designer.cs`

**Example DbContext:**

```csharp
public class EventServiceDbContext : DbContext
{
    public EventServiceDbContext(DbContextOptions<EventServiceDbContext> options)
        : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Person> Persons => Set<Person>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Pattern> Patterns => Set<Pattern>();
    public DbSet<PatternType> PatternTypes => Set<PatternType>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<EventMaxCount> EventMaxCounts => Set<EventMaxCount>();
    public DbSet<EventType> EventTypes => Set<EventType>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EventServiceDbContext).Assembly);
    }
}
```

### 3.4 Newtonsoft.Json 6.0.4 -> System.Text.Json

| Aspect                      | Recommendation                                                          |
|-----------------------------|-------------------------------------------------------------------------|
| **Primary choice**          | `System.Text.Json` (built into .NET 8, better performance)              |
| **Fallback**                | `Newtonsoft.Json 13.x` if response shape compatibility requires `PreserveReferencesHandling` or other Newtonsoft-specific features |
| **Current config**          | `WebApiConfig.cs` sets `PreserveReferencesHandling.Objects` on the JSON formatter |
| **Migration note**          | `System.Text.Json` supports reference handling via `ReferenceHandler.Preserve` in .NET 8 |

**Action Items:**
1. Audit all API responses for circular reference patterns (Event -> Pattern -> Session -> Attendance -> Person)
2. If circular references exist in responses, configure `JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles`
3. Test response JSON shape parity between old and new serializers
4. If full backward compatibility is required, use `builder.Services.AddControllers().AddNewtonsoftJson()` with `Microsoft.AspNetCore.Mvc.NewtonsoftJson` package

### 3.5 MSTest v1 -> MSTest v3 or xUnit

| Current                                                    | Target                                                      |
|------------------------------------------------------------|-------------------------------------------------------------|
| `Microsoft.VisualStudio.QualityTools.UnitTestFramework`    | `MSTest.TestFramework` 3.x + `MSTest.TestAdapter` 3.x      |
| `[TestClass]` / `[TestMethod]`                             | Same attributes (MSTest v3) or `[Fact]`/`[Theory]` (xUnit)  |
| Visual Studio Test Runner only                             | `dotnet test` CLI runner                                     |
| No mocking framework                                       | Add `Moq` or `NSubstitute` for service/repository mocking   |

**Recommendation:** Use **xUnit** for the new project:
- Better async test support
- Built-in dependency injection for test fixtures
- Industry standard for .NET Core / .NET 8 projects
- Compatible with `dotnet test` and all CI/CD platforms

### 3.6 Remove Dead Dependencies

The following NuGet packages are present in the current `packages.config` and are **not needed** for the API-only microservice:

| Package                                  | Version   | Reason for Removal                               |
|------------------------------------------|-----------|--------------------------------------------------|
| `AngularJS.Core`                         | 1.5.8     | Client-side framework; no views in microservice  |
| `jQuery`                                 | 1.10.2    | Client-side library                              |
| `jQuery.Validation`                      | 1.11.1    | Client-side validation                           |
| `jquery-timepicker-jt`                   | 1.9.0     | Client-side time picker widget                   |
| `bootstrap`                              | 3.0.0     | CSS framework for views                          |
| `FontAwesome`                            | 4.6.3     | Icon font for views                              |
| `iTextSharp`                             | 5.5.10    | PDF generation (not used by EventService)        |
| `jqGridWebApi`                           | 1.1.4     | Grid widget integration                          |
| `Modernizr`                              | 2.6.2     | Browser feature detection                        |
| `Respond`                                | 1.2.0     | IE8 responsive design polyfill                   |
| `WebGrease`                              | 1.5.2     | CSS/JS minification                              |
| `Antlr`                                  | 3.4.1.9004| Parser generator (WebGrease dependency)          |
| `Moment.js`                              | 2.17.1    | Client-side date library                         |
| `Microsoft.AspNet.Web.Optimization`      | 1.1.3     | Bundling/minification for views                  |
| `Microsoft.jQuery.Unobtrusive.Validation`| 3.2.3     | Client-side validation integration               |
| `Microsoft.AspNet.Razor`                 | 3.2.3     | Razor view engine (no views in microservice)     |
| `Microsoft.AspNet.WebPages`              | 3.2.3     | Web Pages framework                              |
| `Microsoft.AspNet.Mvc`                   | 5.2.3     | MVC framework (replaced by ASP.NET Core)         |
| `Microsoft.ApplicationInsights.*`        | 2.0.0     | Legacy App Insights SDK (replace with OpenTelemetry) |
| `Microsoft.CodeDom.Providers.*`          | 1.0.0     | Roslyn compiler for legacy project               |
| `Microsoft.Net.Compilers`                | 1.0.0     | Legacy Roslyn compiler                           |

**New microservice NuGet dependencies (minimal set):**

| Package                                           | Purpose                                    |
|---------------------------------------------------|--------------------------------------------|
| `Microsoft.EntityFrameworkCore.SqlServer`          | EF Core SQL Server provider                |
| `Microsoft.EntityFrameworkCore.Design`             | EF Core tooling (dev dependency)           |
| `Microsoft.AspNetCore.Diagnostics.HealthChecks`    | Health check middleware                    |
| `AspNetCore.HealthChecks.SqlServer`                | SQL Server health check                   |
| `OpenTelemetry.Extensions.Hosting`                 | Distributed tracing                        |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol`     | OTLP exporter                             |
| `Swashbuckle.AspNetCore`                           | OpenAPI/Swagger documentation              |

---

## 4. Containerization Plan

### 4.1 Target Platform

- **Container OS**: Linux (EventService has no Windows-specific dependencies such as `System.DirectoryServices`)
- **Base image (runtime)**: `mcr.microsoft.com/dotnet/aspnet:8.0-alpine` (minimal Alpine-based image for smallest footprint)
- **Base image (build)**: `mcr.microsoft.com/dotnet/sdk:8.0` (full SDK for compilation)
- **Target image size**: < 200 MB

### 4.2 Multi-Stage Dockerfile

```dockerfile
# ============================================================
# Stage 1: Build
# ============================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0@sha256:<pin-digest-here> AS build
WORKDIR /src

# Copy project files and restore dependencies
COPY ["src/EventService.Api/EventService.Api.csproj", "EventService.Api/"]
COPY ["src/EventService.Core/EventService.Core.csproj", "EventService.Core/"]
COPY ["src/EventService.Data/EventService.Data.csproj", "EventService.Data/"]
COPY ["src/EventService.Model/EventService.Model.csproj", "EventService.Model/"]
RUN dotnet restore "EventService.Api/EventService.Api.csproj"

# Copy all source and build
COPY src/ .
RUN dotnet publish "EventService.Api/EventService.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ============================================================
# Stage 2: Runtime
# ============================================================
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine@sha256:<pin-digest-here> AS runtime

# STIG: Run as non-root user
RUN addgroup -S appgroup && adduser -S appuser -G appgroup
USER appuser

WORKDIR /app
COPY --from=build /app/publish .

# STIG: Expose only the application port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=5s --retries=3 \
    CMD wget --no-verbose --tries=1 --spider http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "EventService.Api.dll"]
```

### 4.3 Configuration Externalization

Replace the current `Web.config` XML pattern with environment variables and ASP.NET Core configuration:

**Current (`Web.config`):**
```xml
<connectionStrings>
    <add name="ELSOContext"
         connectionString="Server=[SERVERNAME]; Initial Catalog=[DB]; Integrated Security=True;MultipleActiveResultSets=True;"
         providerName="System.Data.SqlClient" />
</connectionStrings>
```

**New (`appsettings.json` template -- values overridden by environment/secrets):**
```json
{
  "ConnectionStrings": {
    "EventServiceDb": "Server=<host>;Database=<db>;User Id=<user>;Password=<password>;Encrypt=true;TrustServerCertificate=false;MultipleActiveResultSets=true;"
  },
  "Kestrel": {
    "EndpointDefaults": {
      "Protocols": "Http1AndHttp2"
    }
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  }
}
```

**Environment variable override pattern:**
```bash
# Connection string injected at runtime (from Kubernetes Secret or Vault)
ConnectionStrings__EventServiceDb="Server=sql.internal;Database=ELSO3A;User Id=svc_eventapi;Password=${DB_PASSWORD};Encrypt=true;TrustServerCertificate=false;"
```

### 4.4 Health Checks

Implement ASP.NET Core health check middleware:

```csharp
// Program.cs
builder.Services.AddHealthChecks()
    .AddSqlServer(
        connectionString: builder.Configuration.GetConnectionString("EventServiceDb")!,
        name: "sqlserver",
        tags: new[] { "db", "sql", "ready" });

// Map endpoints
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => true,
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false  // Liveness: just check if app is running
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")  // Readiness: check DB connectivity
});
```

### 4.5 Container Registry Strategy

| Item                    | Recommendation                                                          |
|-------------------------|-------------------------------------------------------------------------|
| **Registry**            | Organization-specific container registry (e.g., Azure Container Registry, AWS ECR, or Harbor) |
| **Image naming**        | `<registry>/elso/event-service:<version>-<git-sha>`                     |
| **Tag policy**          | Pin to specific digests in deployment manifests; never use `latest`      |
| **Scanning**            | Integrate Trivy or Grype into CI pipeline for CVE scanning before push  |
| **Signing**             | Use Cosign (Sigstore) for image signing and verification                |

### 4.6 Orchestration (Kubernetes)

```yaml
# deployment.yaml (excerpt)
apiVersion: apps/v1
kind: Deployment
metadata:
  name: event-service
spec:
  replicas: 2
  template:
    spec:
      securityContext:
        runAsNonRoot: true
        runAsUser: 1000
        fsGroup: 1000
        seccompProfile:
          type: RuntimeDefault
      containers:
        - name: event-service
          image: <registry>/elso/event-service@sha256:<digest>
          ports:
            - containerPort: 8080
          resources:
            requests:
              cpu: "100m"
              memory: "128Mi"
            limits:
              cpu: "500m"
              memory: "256Mi"
          livenessProbe:
            httpGet:
              path: /health/live
              port: 8080
            initialDelaySeconds: 5
            periodSeconds: 10
          readinessProbe:
            httpGet:
              path: /health/ready
              port: 8080
            initialDelaySeconds: 10
            periodSeconds: 15
          securityContext:
            allowPrivilegeEscalation: false
            readOnlyRootFilesystem: true
            capabilities:
              drop:
                - ALL
          volumeMounts:
            - name: tmp
              mountPath: /tmp
          env:
            - name: ASPNETCORE_URLS
              value: "http://+:8080"
            - name: ConnectionStrings__EventServiceDb
              valueFrom:
                secretKeyRef:
                  name: event-service-db
                  key: connection-string
      volumes:
        - name: tmp
          emptyDir: {}
```

---

## 5. STIG Compliance

### 5.1 Application Security & Development STIG (V-222X Series)

#### V-222596: Remove or Disable Unnecessary Services/Functions

| Finding                                             | Remediation                                               |
|-----------------------------------------------------|-----------------------------------------------------------|
| `AddPersonToEvent()` throws `NotImplementedException` | Remove dead method from `EventService` and `IEventService` |
| `Put(int id, string value)` is an empty stub        | Remove empty endpoint from controller                      |
| `GetEventByOrganizer` uses `PersonService`          | Exclude from microservice (out of scope)                   |
| `AddOrganizer` uses `PersonService`                 | Exclude from microservice (out of scope)                   |
| `Post` (create event) uses `PersonService` + `LKUPService` | Exclude from microservice initially               |
| Legacy EDMX/T4 artifacts                            | Do not port; use Code-First only                          |
| `oldSchema/` deprecated model classes               | Do not port                                               |

#### V-222602: Use TLS 1.2+ for All Data in Transit

```csharp
// Program.cs -- Kestrel TLS configuration
builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureHttpsDefaults(httpsOptions =>
    {
        httpsOptions.SslProtocols = System.Security.Authentication.SslProtocols.Tls12
                                  | System.Security.Authentication.SslProtocols.Tls13;
    });
});

// Enforce HTTPS redirection
app.UseHttpsRedirection();
app.UseHsts();
```

When deployed behind a TLS-terminating reverse proxy or ingress controller, configure Kestrel to trust forwarded headers:

```csharp
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});
app.UseForwardedHeaders();
```

#### V-222612: Input Validation on All API Endpoints

```csharp
// Example: Validate event ID parameter
[HttpGet("{id:int}")]
public IActionResult Get(int id)
{
    if (id <= 0)
        return BadRequest("id must be a positive integer");

    // ... existing logic
}

// Use FluentValidation or DataAnnotations for complex request models
// Register validation filters globally:
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationFilter>();
});
```

**Validation requirements for all endpoints:**
- Integer IDs: must be positive (`> 0`)
- String parameters: length limits, character whitelist
- Request bodies: validated via `[Required]`, `[StringLength]`, `[Range]` attributes or FluentValidation
- Model state validation: automatic via `[ApiController]` attribute behavior

#### V-222609: No Embedded Authentication Data

| Current Issue                                        | Remediation                                               |
|------------------------------------------------------|-----------------------------------------------------------|
| Connection string in `Web.config` with placeholder credentials | Externalize via environment variables or secrets manager |
| `Integrated Security=True` pattern                   | Switch to SQL Authentication with credentials from Kubernetes Secrets or Vault |
| No secrets in source code                            | Enforce via `.gitignore`, pre-commit hooks, and secret scanning in CI |

#### V-222607: Error Messages Must Not Reveal Sensitive Information

The current codebase already follows a good pattern of returning generic error messages:

```csharp
// Current pattern (maintain this):
return Request.CreateErrorResponse(HttpStatusCode.InternalServerError, "Error retrieving events");
```

**New implementation:**

```csharp
// Global exception handler middleware
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        var error = context.Features.Get<IExceptionHandlerFeature>();
        if (error != null)
        {
            // Log full exception internally
            var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(error.Error, "Unhandled exception");

            // Return generic message to client
            await context.Response.WriteAsJsonAsync(new
            {
                error = "An internal error occurred. Please try again later."
            });
        }
    });
});

// Ensure no developer exception page in production
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}
```

### 5.2 Container Platform STIG / Kubernetes STIG

| Requirement                              | Implementation                                                            |
|------------------------------------------|---------------------------------------------------------------------------|
| **Run as non-root**                      | `USER appuser` in Dockerfile; `runAsNonRoot: true` in pod security context |
| **Read-only root filesystem**            | `readOnlyRootFilesystem: true`; mount `/tmp` as `emptyDir` for temp files  |
| **No privileged mode**                   | `allowPrivilegeEscalation: false`; `capabilities.drop: ["ALL"]`           |
| **Image CVE scanning**                   | Trivy/Grype in CI pipeline; block deployment on critical/high CVEs        |
| **Minimal base image**                   | Alpine variant: `mcr.microsoft.com/dotnet/aspnet:8.0-alpine`             |
| **Pin image digests**                    | Use `@sha256:<digest>` in deployment manifests, not `:latest`             |
| **Resource limits**                      | CPU: 100m request / 500m limit; Memory: 128Mi request / 256Mi limit      |
| **Network policy**                       | Allow egress only to SQL Server; deny all other egress by default         |
| **Pod security standards**               | Enforce `restricted` Pod Security Standard at namespace level             |
| **Service account**                      | Dedicated service account; `automountServiceAccountToken: false` unless needed |

### 5.3 Web Server STIG (Kestrel)

#### Remove Server Information Headers

```csharp
// Program.cs
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;  // Remove "Server: Kestrel" header
});
```

#### Security Headers Middleware

```csharp
// Add security headers to all responses
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    headers["X-XSS-Protection"] = "0";  // Modern browsers: CSP replaces this
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    headers.Remove("X-Powered-By");

    await next();
});
```

#### Disable Directory Browsing

Not applicable -- ASP.NET Core does not enable directory browsing or static file serving by default. Do **not** add `app.UseStaticFiles()` or `app.UseDirectoryBrowser()` to the microservice pipeline.

#### Logging and Auditing

```csharp
// Structured logging with Serilog or built-in ILogger
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
});

// Log all HTTP requests
app.UseHttpLogging();
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod
                          | HttpLoggingFields.RequestPath
                          | HttpLoggingFields.ResponseStatusCode
                          | HttpLoggingFields.Duration;
});
```

### 5.4 Database STIG Considerations

| Requirement                                  | Implementation                                                         |
|----------------------------------------------|------------------------------------------------------------------------|
| **Encrypted connections**                    | Connection string: `Encrypt=true;TrustServerCertificate=false`         |
| **Least-privilege DB account**               | Create dedicated SQL login `svc_eventapi_ro` with `SELECT` only on required tables; `svc_eventapi_rw` with `SELECT`, `INSERT`, `UPDATE`, `DELETE` on event-related tables only |
| **No integrated security from container**    | Use SQL Authentication (username/password) since container is not domain-joined |
| **Secrets management**                       | Store DB credentials in Kubernetes Secrets (encrypted at rest with KMS) or HashiCorp Vault; inject as environment variables |
| **Connection string must not be logged**     | Configure EF Core to not log connection strings: `options.EnableSensitiveDataLogging(false)` |
| **Audit trail**                              | Enable SQL Server Audit on the ELSO3A database for the service account |

**Recommended database accounts:**

| Account              | Permissions                                                      | Usage                              |
|----------------------|------------------------------------------------------------------|------------------------------------|
| `svc_eventapi_ro`    | `SELECT` on `EVNT`, `PRSN`, `PRSRPRTCPN`, `PRERASGNT`, `RCURPATRN`, `RCURPATRN_SESN`, `RCURPATRN_TYP_REF`, `PRSN_ROLE_CD_REF`, `EVNT_PRSN_ROLE_MAX_CNT`, `EVNT_TYP_CD_REF` | Read-only API endpoints |
| `svc_eventapi_rw`    | Above + `INSERT`, `UPDATE`, `DELETE` on `EVNT`, `PRSRPRTCPN`, `PRERASGNT`, `RCURPATRN`, `RCURPATRN_SESN`, `EVNT_PRSN_ROLE_MAX_CNT` | Write operations (sign-in, register, delete) |

---

## 6. Migration Steps (Phased)

### Phase 1: Foundation -- New Project & Data Layer

**Duration estimate:** 2-3 sprints

| Step | Task                                                                              | Details                                                                   |
|------|-----------------------------------------------------------------------------------|---------------------------------------------------------------------------|
| 1.1  | Create new .NET 8 solution                                                        | `EventService.Api`, `EventService.Core`, `EventService.Data`, `EventService.Model` projects |
| 1.2  | Scaffold entity models from existing DB                                            | `dotnet ef dbcontext scaffold` from ELSO3A database                       |
| 1.3  | Clean up scaffolded models                                                         | Align property names with existing `Event.cs`, `Person.cs`, etc.          |
| 1.4  | Create Fluent API configurations                                                   | Map to legacy column names (`EVNT_UID`, `FNM`, `PHNNUM`, etc.)           |
| 1.5  | Port `Repository<T>` generic base                                                  | Adapt from `System.Data.Entity` to `Microsoft.EntityFrameworkCore`        |
| 1.6  | Port `EventRepository`                                                              | Migrate all query methods, update `Include()` syntax                      |
| 1.7  | Port `UnitOfWork`                                                                   | Simplify: may replace with direct `DbContext` injection in .NET 8         |
| 1.8  | Create baseline EF Core migration                                                   | `dotnet ef migrations add InitialBaseline` (matches existing schema)      |
| 1.9  | Validate data access against existing database                                      | Integration test: connect to dev DB, verify query results match legacy    |

**Key decisions:**
- Consider whether `UnitOfWork` is still needed or if `DbContext`'s built-in change tracking and `SaveChanges()` is sufficient
- `EventRepository` currently instantiates `PersonRepository` internally (in `SignIn`, `Register`, `IsSignedIn`, `IsRegister`); refactor to inject `DbContext` directly for person lookups

### Phase 2: Service & API Layer

**Duration estimate:** 2 sprints

| Step | Task                                                                              | Details                                                                   |
|------|-----------------------------------------------------------------------------------|---------------------------------------------------------------------------|
| 2.1  | Port `IEventService` and `EventService`                                           | Register in DI container; constructor injection of `UnitOfWork` or `DbContext` |
| 2.2  | Port `EventViewModel` and `PersonViewModel`                                       | DTO classes for API response shaping                                      |
| 2.3  | Implement read-only API endpoints                                                  | 8 GET endpoints matching existing route patterns                          |
| 2.4  | Implement write endpoints (sign-in, register, unregister, delete)                 | Port from `EventsController` -- these only use `EventService`             |
| 2.5  | Remove dead code                                                                   | `AddPersonToEvent()` (NotImplementedException), empty `Put()` stub        |
| 2.6  | Configure `Program.cs`                                                             | DI registration, middleware pipeline, JSON serialization options           |
| 2.7  | Implement health checks                                                            | `/health`, `/health/live`, `/health/ready` endpoints                      |
| 2.8  | Add STIG-compliant security headers                                                | Middleware for X-Content-Type-Options, HSTS, CSP, etc.                    |
| 2.9  | Configure TLS                                                                      | Kestrel TLS 1.2+ minimum; HTTPS redirection                              |
| 2.10 | Add global exception handling                                                      | Generic error responses; internal structured logging                      |
| 2.11 | API contract validation                                                            | Compare JSON responses between legacy and new service for each endpoint   |

### Phase 3: Testing

**Duration estimate:** 1-2 sprints

| Step | Task                                                                              | Details                                                                   |
|------|-----------------------------------------------------------------------------------|---------------------------------------------------------------------------|
| 3.1  | Set up test projects                                                               | `EventService.UnitTests`, `EventService.IntegrationTests`                 |
| 3.2  | Port existing tests from `ELSO.Web.Tests` and `ELSO.DAL.Test`                    | Convert MSTest v1 -> xUnit syntax                                         |
| 3.3  | Add unit tests for `EventService`                                                  | Mock `EventRepository` / `DbContext` with in-memory provider              |
| 3.4  | Add unit tests for `EventsController`                                              | Test action results, status codes, error handling                         |
| 3.5  | Add integration tests                                                              | Use `WebApplicationFactory<Program>` with test database                   |
| 3.6  | API contract tests                                                                 | Verify JSON response shape matches legacy for backward compatibility      |
| 3.7  | Security tests                                                                     | Verify security headers, TLS enforcement, input validation                |
| 3.8  | Achieve test coverage parity                                                       | Match or exceed existing test coverage                                    |

### Phase 4: Containerization & CI/CD

**Duration estimate:** 1 sprint

| Step | Task                                                                              | Details                                                                   |
|------|-----------------------------------------------------------------------------------|---------------------------------------------------------------------------|
| 4.1  | Create multi-stage Dockerfile                                                      | Build + Alpine runtime stages; non-root user; health check                |
| 4.2  | Create `.dockerignore`                                                             | Exclude test projects, docs, IDE files                                    |
| 4.3  | Set up CI pipeline                                                                 | Build -> Test -> Image Build -> Image Scan -> Push to registry            |
| 4.4  | Integrate image scanning                                                           | Trivy or Grype; fail pipeline on critical/high CVEs                       |
| 4.5  | Create Kubernetes manifests                                                        | Deployment, Service, Ingress, NetworkPolicy, HPA                          |
| 4.6  | Create Helm chart or Kustomize overlays                                            | Environment-specific configurations (dev, staging, prod)                  |
| 4.7  | Configure secrets management                                                       | Kubernetes Secrets with KMS encryption or Vault integration               |
| 4.8  | Verify container runs locally                                                      | `docker compose` with local SQL Server for developer testing              |

### Phase 5: Deployment & Observability

**Duration estimate:** 1-2 sprints

| Step | Task                                                                              | Details                                                                   |
|------|-----------------------------------------------------------------------------------|---------------------------------------------------------------------------|
| 5.1  | Deploy to staging environment                                                      | Container platform deployment with all STIG controls                      |
| 5.2  | Replace Application Insights 2.0                                                  | Implement OpenTelemetry with OTLP exporter (or modern App Insights SDK)   |
| 5.3  | Configure structured logging                                                       | JSON-formatted logs to centralized log aggregation                        |
| 5.4  | Set up metrics                                                                     | Request rate, latency (p50/p95/p99), error rate, DB connection pool       |
| 5.5  | Create dashboards                                                                  | Grafana or equivalent for service health visibility                       |
| 5.6  | Configure alerting                                                                 | Alert on error rate > threshold, latency degradation, health check failure|
| 5.7  | Run STIG compliance scan                                                           | Validate all applicable STIG controls pass                                |
| 5.8  | Performance/load testing                                                           | Verify response times under expected load                                 |

### Phase 6: Traffic Migration (Strangler Fig)

**Duration estimate:** 1-2 sprints

| Step | Task                                                                              | Details                                                                   |
|------|-----------------------------------------------------------------------------------|---------------------------------------------------------------------------|
| 6.1  | Configure reverse proxy routing                                                    | Route `/api/Events/*` read-only traffic to new microservice               |
| 6.2  | Implement feature flag                                                             | Gradual rollout: 10% -> 25% -> 50% -> 100% traffic shift                 |
| 6.3  | Monitor during canary period                                                       | Compare error rates, latency, response shapes between old and new         |
| 6.4  | Validate with consumers                                                            | Confirm AngularJS frontend and any other API consumers work correctly     |
| 6.5  | Full traffic cutover                                                               | Route 100% of event read traffic to microservice                          |
| 6.6  | Deprecate legacy endpoints                                                         | Mark old `EventsController` endpoints as deprecated in monolith           |
| 6.7  | Remove legacy code                                                                 | After burn-in period, remove ported code from monolith                    |

---

## 7. Risk Register

| # | Risk                                                              | Likelihood | Impact  | Mitigation                                                                     |
|---|-------------------------------------------------------------------|------------|---------|--------------------------------------------------------------------------------|
| 1 | **EF6 EDMX -> EF Core schema mismatch**                          | Medium     | High    | Scaffold from live DB, not from EDMX; compare generated models column-by-column against existing `dELSO3AEntities` mappings |
| 2 | **Connection string / auth model change**                         | Low        | High    | Windows Integrated Auth won't work from Linux container; must provision SQL Auth accounts and test connectivity before migration |
| 3 | **API contract breaking changes**                                 | Medium     | High    | Create contract tests comparing JSON response shapes; use `Newtonsoft.Json` `PreserveReferencesHandling` compatibility mode if needed |
| 4 | **Dual-write period / data consistency**                          | Low        | Medium  | EventService reads and writes go to the same SQL Server database; no dual-write needed since both old and new service share the DB |
| 5 | **Legacy column name mapping errors**                             | Medium     | Medium  | Comprehensive integration tests against dev database; verify all 10+ entity table mappings |
| 6 | **Performance regression**                                        | Low        | Medium  | Benchmark EF Core vs EF6 query performance; EF Core is generally faster but query translation differs |
| 7 | **`PersonRepository` coupling in `EventRepository`**              | High       | Medium  | `EventRepository.SignIn()`, `Register()`, `IsSignedIn()`, `IsRegister()` internally create `PersonRepository`; refactor to use `DbContext.Set<Person>()` directly |
| 8 | **Missing test coverage for write operations**                    | Medium     | Medium  | Current test suite coverage is unknown; write comprehensive tests for sign-in, register, unregister, delete flows before migration |
| 9 | **Alpine image compatibility**                                    | Low        | Low     | Some globalization/ICU issues on Alpine; test date formatting and culture-specific operations; fallback to Debian-slim if needed |
| 10| **Team .NET 8 / container expertise**                             | Medium     | Medium  | Allocate training time; pair programming on initial setup; document decisions in ADRs |

---

## 8. Success Criteria

### Functional Criteria

| Criterion                                                        | Measurement                                       |
|------------------------------------------------------------------|---------------------------------------------------|
| All 8 read-only event API endpoints functional                   | API contract tests pass (JSON shape matches legacy)|
| Write operations functional (SignIn, Register, Unregister, Delete)| Integration tests pass against test database       |
| Health check endpoints responding                                | `/health`, `/health/live`, `/health/ready` return 200 |
| OpenAPI documentation generated                                  | Swagger UI accessible at `/swagger`                |

### Security / Compliance Criteria

| Criterion                                                        | Measurement                                       |
|------------------------------------------------------------------|---------------------------------------------------|
| Passes STIG compliance scan                                      | Zero critical/high findings on applicable STIG checklist |
| TLS 1.2+ enforced                                                | SSL Labs or equivalent scan shows A rating         |
| Security headers present on all responses                        | Automated header verification tests pass           |
| No secrets in source code or container image                     | Secret scanning in CI passes; image scan clean     |
| Container runs as non-root                                       | `docker inspect` confirms non-root user            |
| Database connections encrypted                                   | SQL Server audit log confirms encrypted connections|

### Operational Criteria

| Criterion                                                        | Measurement                                       |
|------------------------------------------------------------------|---------------------------------------------------|
| Container image under 200 MB                                     | `docker images` output                            |
| Automated CI/CD pipeline with image vulnerability scanning       | Pipeline runs successfully; blocks on critical CVEs|
| Zero-downtime deployment capability                              | Rolling update with health check gates             |
| Structured logging operational                                   | Logs visible in centralized aggregation platform   |
| Monitoring dashboards and alerting configured                    | Alerts fire correctly on synthetic test failures   |
| Response time < 200ms p95 for read endpoints                     | Load test results                                  |
| Successful canary deployment with traffic shift                  | 100% traffic served by new service with zero errors|

---

## Appendix A: File Dependency Graph

```
EventsController (API Layer)
    |
    +-- EventService (Service Layer)
    |       |
    |       +-- UnitOfWork
    |               |
    |               +-- EventRepository : Repository<Event>
    |               |       |
    |               |       +-- dELSO3AEntities (DbContext -> SQL Server)
    |               |       |
    |               |       +-- Entity Models:
    |               |           Event, Person, Attendance, Registration,
    |               |           Session, Pattern, PatternType, Role,
    |               |           EventMaxCount, EventType, BaseEntity
    |               |
    |               +-- (PersonRepository -- used internally by EventRepository
    |                    for SignIn/Register/IsSignedIn/IsRegister;
    |                    refactor target)
    |
    +-- EventViewModel (DTO)
    +-- PersonViewModel (DTO)
```

## Appendix B: Current API Endpoint Inventory

| HTTP Method | Route                              | Service Method(s) Used                     | In Scope? | Notes                           |
|-------------|------------------------------------|--------------------------------------------|-----------|----------------------------------|
| GET         | `/api/Events`                      | `EventService.GetAll()`                    | Yes       | Read-only                        |
| GET         | `/api/Events/{id}`                 | `EventService.GetEventByUID()`             | Yes       | Read-only; validates id > 0      |
| GET         | `/api/Events/PastEvents`           | `EventService.GetPastEvents()`             | Yes       | Read-only                        |
| GET         | `/api/Events/UpcomingMeetings`     | `EventService.UpcomingMeetings()`          | Yes       | Read-only; next 21 days          |
| GET         | `/api/Events/GetAttendees?id=`     | `EventService.GetAttendees()`              | Yes       | Read-only; participants only     |
| GET         | `/api/Events/GetAllAttendees?id=`  | `EventService.GetAllAttendees()`           | Yes       | Read-only; all roles             |
| GET         | `/api/Events/GetRegisterees?id=`   | `EventService.GetRegisterees()`            | Yes       | Read-only; participants only     |
| GET         | `/api/Events/GetAllRegisterees?id=`| `EventService.GetAllRegisterees()`         | Yes       | Read-only; all roles             |
| GET         | `/api/Events/GetEventByOrganizer`  | `PersonService.getUserInfobyPIN()`         | No        | Depends on PersonService + AD    |
| POST        | `/api/Events`                      | `PersonService`, `LKUPService`, `EventService` | Deferred | Cross-service dependency     |
| POST        | `/api/` (AddOrganizer)             | `PersonService.getUserInfobyPIN()`         | No        | Depends on PersonService + AD    |
| PUT         | `/api/Events/{id}`                 | _(empty stub)_                             | Remove    | Dead code (V-222596)             |

## Appendix C: Entity-to-Table Mapping Reference

| Entity Class       | DB Table                    | Primary Key Column      | Key Relationships                         |
|--------------------|-----------------------------|-------------------------|-------------------------------------------|
| `Event`            | `EVNT`                      | `EVNT_UID`              | Has many Patterns, Registrations, EventMaxCounts |
| `Person`           | `PRSN`                      | `PRSN_UID`              | Has many Attendances, Registrations        |
| `Attendance`       | `PRSRPRTCPN`                | Composite               | Belongs to Session, Person                 |
| `Registration`     | `PRERASGNT`                 | Composite               | Belongs to Event, Person                   |
| `Session`          | `RCURPATRN_SESN`            | `RCURPATRN_SESN_UID`    | Belongs to Pattern; has many Attendances   |
| `Pattern`          | `RCURPATRN`                 | `RCURPATRN_UID`         | Belongs to Event; has many Sessions        |
| `PatternType`      | `RCURPATRN_TYP_REF`        | `RCURPATRN_TYP_CD`      | Referenced by Pattern                      |
| `Role`             | `PRSN_ROLE_CD_REF`         | `PRSN_ROLE_CD`          | Referenced by Attendance, Registration     |
| `EventMaxCount`    | `EVNT_PRSN_ROLE_MAX_CNT`   | Composite               | Belongs to Event                           |
| `EventType`        | `EVNT_TYP_CD_REF`          | `EVNT_TYP_CD`           | Referenced by Event                        |
