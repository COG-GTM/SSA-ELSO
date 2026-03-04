# EventService Modernization Assessment and Plan

> **Document Type:** Planning & Assessment  
> **Status:** Draft — For Review Before Implementation  
> **Vertical Slice:** EventService  
> **Source Repository:** COG-GTM/SSA-ELSO  
> **Target Runtime:** .NET 8 (LTS)  
> **Date:** March 2026  

---

## Table of Contents

1. [Executive Summary](#1-executive-summary)
2. [Legacy Assessment Summary](#2-legacy-assessment-summary)
3. [Architecture: Current vs. Modernized](#3-architecture-current-vs-modernized)
4. [Modernization Plan (Detailed Steps)](#4-modernization-plan-detailed-steps)
5. [Testing Plan](#5-testing-plan)
6. [STIG Compliance](#6-stig-compliance)
7. [Files in Scope](#7-files-in-scope)
8. [Out of Scope](#8-out-of-scope)
9. [Risks and Mitigations](#9-risks-and-mitigations)

---

## 1. Executive Summary

The **EventService** vertical slice is being extracted from the SSA-ELSO monolith — a .NET Framework 4.5.2 ASP.NET MVC application originally built for Visual Studio 2015 on Windows — and modernized to **.NET 8** as a standalone, containerized microservice.

### Goals

| # | Goal | Rationale |
|---|------|-----------|
| 1 | **Eliminate EOL dependencies** | .NET Framework 4.5.2, SQL Server 2012, AngularJS 1.5.8, and numerous other libraries reached end-of-life between 2019 and 2022. Continued use exposes the system to unpatched CVEs and compliance gaps. |
| 2 | **Enable Linux containerization** | The monolith is bound to Windows (IIS Express, Windows Authentication). The modernized EventService will run in a Linux Docker container, enabling deployment to any container orchestrator. |
| 3 | **Improve testability** | The legacy codebase has minimal test coverage (MSTest smoke tests only). The modernized service will ship with comprehensive unit and integration tests using xUnit, Moq, and EF Core InMemory. |
| 4 | **Achieve STIG compliance** | The modernized service must satisfy applicable DISA STIG controls for Application Security, Container Platforms, and SQL Server. This document identifies all relevant controls and provides an implementation plan. |

The EventService was selected as the **optimal first vertical slice** because it is a pure database-backed CRUD service with zero external dependencies (no Active Directory, no GAL service), clean interface boundaries, and touches every layer of the stack — making it the ideal candidate to establish the end-to-end modernization pattern for future slices.

---

## 2. Legacy Assessment Summary

### 2.1 EOL and Outdated Frameworks (Full Repo Context)

The following table catalogs all outdated frameworks and libraries identified across the entire SSA-ELSO repository:

| Technology | Current Version in Repo | Latest Stable | EOL / Status | Severity |
|---|---|---|---|---|
| .NET Framework | 4.5.2 | 4.8.1 (.NET 8 LTS for new work) | **EOL April 2022** | **Critical** |
| AngularJS | 1.5.8 | — (superseded by Angular 17+) | **EOL December 2021** | **Critical** |
| jQuery | 1.10.2 | 3.7.x | Severely outdated; known XSS CVEs (CVE-2015-9251, CVE-2019-11358, CVE-2020-11022/11023) | **Critical** |
| SQL Server | 2012 | 2022 | **EOL July 2022** | **Critical** |
| Bootstrap | 3.0.0 | 5.3.x | **EOL July 2019** | **High** |
| ASP.NET MVC | 5.2.3 | ASP.NET Core 8 | Maintenance only; no new features | **High** |
| ASP.NET Web API | 5.2.3 | ASP.NET Core 8 | Maintenance only; no new features | **High** |
| Entity Framework | 6.1.3 | EF Core 8 | Outdated; EF6 in maintenance mode | **High** |
| Newtonsoft.Json | 6.0.4 | 13.0.x | Outdated; known deserialization CVEs in older versions | **High** |
| iTextSharp | 5.5.10 | iText 8.x (AGPL) | Unmaintained; commercial fork only | **Medium** |
| Application Insights | 2.0.0 | 2.22.x+ | Outdated; missing modern telemetry features | **Medium** |
| Modernizr | 2.6.2 | 3.13.x | Outdated | **Low** |
| Moment.js | 2.17.1 | 2.30.x (maintenance) | In maintenance mode; recommend migration to date-fns or Temporal | **Low** |
| Font Awesome | 4.6.3 | 6.5.x | Outdated | **Low** |
| jQuery UI | 1.10.0 | 1.13.x | Outdated; known CVEs | **Medium** |
| jQuery Validation | 1.11.1 | 1.20.x | Outdated | **Low** |
| KnockoutJS | (present in repo) | 3.5.x | Unmaintained; no active development | **Low** |
| Visual Studio | 2015 | 2022 | **EOL** | **Medium** |

### 2.2 EventService-Specific Legacy Debt

The following table focuses on which outdated frameworks are directly used within the EventService vertical slice files:

| File | Outdated Dependencies | Notes |
|---|---|---|
| `ELSO.Web/Controllers/EventsController.cs` | ASP.NET Web API 5.2.3, Newtonsoft.Json 6.0.4 | Web API controller serving JSON to client-side JavaScript |
| `ELSO.Web/Controllers/EventController.cs` | ASP.NET MVC 5.2.3 | MVC controller serving HTML views (Create, SignIn, Edit, Delete) |
| `ELSO.Services/EventService.cs` | .NET Framework 4.5.2 only | Pure business logic; no direct NuGet dependency — cleanest file to port |
| `ELSO.Data/Repositories/EventRepository.cs` | Entity Framework 6.1.3 | CRUD + sign-in/register/unregister operations on EVNT and related tables |
| `ELSO.Data/Repositories/UnitOfWork.cs` | Entity Framework 6.1.3 | Wraps all repositories; services call `_uow.EventRepository`, etc. |
| `ELSO.Model/Event.cs` and related entities | Entity Framework 6.1.3 (data annotations, EDMX/T4 templates) | Domain entities with legacy abbreviated column names |
| `ELSO.Web/Views/Event/Index.cshtml` | AngularJS 1.5.8 | Client-side event listing |
| `ELSO.Web/Views/Event/SignIn.cshtml` | jQuery 1.10.2, jQuery DataTables | Client-side sign-in page |
| `ELSO.Web/Scripts/ELSO/create.js` | jQuery 1.10.2 | Client-side event creation logic |

**Key finding:** The EventService has **NO dependency on Active Directory or the GAL service**, making it the cleanest extraction candidate in the entire codebase.

### 2.3 Why EventService Was Selected

The EventService was selected as the first vertical slice for modernization based on the following criteria:

1. **Pure database-backed CRUD with zero external dependencies** — No Active Directory lookups, no GAL HTTP calls, no Windows Authentication constraints. Every other service in the monolith (PersonService, UserService) requires AD or GAL integration.

2. **Clean interface boundaries** — The service layer exposes `IEventService` and the data layer exposes `IEventRepository`, providing natural seams for extraction and testing.

3. **Touches every layer of the stack** — API Controller -> Service -> Repository -> Entity Framework -> SQL Server. Modernizing this slice exercises the full migration pattern from top to bottom.

4. **Can be containerized on Linux** — Without Windows Authentication or COM dependencies, the modernized EventService can run in a standard Linux container, which is not possible for AD-dependent services.

5. **Demonstrates the full modernization pattern** — Successfully modernizing EventService establishes a repeatable playbook (project structure, EF Core migration strategy, testing approach, Dockerfile, STIG compliance) that can be applied to every subsequent service slice.

---

## 3. Architecture: Current vs. Modernized

### 3.1 Current Architecture

The existing SSA-ELSO monolith follows a layered architecture where all services share a single deployment unit:

```
ELSO.Web (ASP.NET MVC 5 + Web API 5.2.3)
├── EventsController    (ApiController — JSON endpoints)
├── EventController     (MVC Controller — HTML views)
├── PeopleAPIController (ApiController)
├── PeopleController    (MVC Controller)
└── HomeController      (MVC Controller)
        │
        ▼
ELSO.Services (.NET Framework 4.5.2)
├── EventService   : IEventService
├── PersonService  : IPersonService
├── UserService    : IUserService
└── LKUPService
        │
        ▼
ELSO.Data (Entity Framework 6.1.3)
├── UnitOfWork
│   ├── EventRepository    : IEventRepository
│   ├── PersonRepository
│   ├── PatternTypeRepository
│   └── Repository<T>     (generic base)
└── ELSOContext (DbContext) ──or── dELSO3AEntities (EDMX ObjectContext)
        │
        ▼
SQL Server 2012 (Integrated Security / Windows Auth)
├── EVNT
├── PRSN
├── PRERASGNT        (Registration)
├── PRSRPRTCPN       (Attendance)
├── RCURPATRN        (Pattern)
├── RCURPATRN_SESN   (Session)
├── EVNT_PRSN_ROLE_MAX_CNT (EventMaxCount)
├── EVNT_TYP_CD_REF  (EventType)
├── PRSN_ROLE_CD_REF (Role)
└── RCURPATRN_TYP_REF (PatternType)
```

**Dependency chain (EventService slice):**

```mermaid
graph TD
    A["EventsController<br/>(Web API 5.2.3)"] --> B["EventService<br/>(ELSO.Services)"]
    A2["EventController<br/>(MVC 5.2.3)"] --> B
    B --> C["UnitOfWork"]
    C --> D["EventRepository"]
    C --> E["PersonRepository<br/>(DB methods only)"]
    C --> F["Repository&lt;T&gt;"]
    D --> G["ELSOContext / dELSO3AEntities<br/>(EF 6.1.3 / EDMX ObjectContext)"]
    E --> G
    F --> G
    G --> H["SQL Server 2012<br/>(Integrated Security)"]
    B --> I["Entity Models<br/>(Event, Pattern, Session,<br/>Attendance, Registration,<br/>EventMaxCount, EventType,<br/>Person, BaseEntity)"]
```

**Key characteristics:**
- Services are instantiated directly in controllers via `new EventService()` — no dependency injection container.
- The `UnitOfWork` creates its own `ELSOContext` instance internally.
- Entity models are defined via both Code First annotations and a legacy EDMX/T4 template (`ELSO3A.edmx`, `ELSO3A.tt`, `ELSO3A.Context.tt`).
- Database connection uses Integrated Security (Windows Authentication) via `ConfigurationManager.ConnectionStrings["ELSOContext"]`.

### 3.2 Modernized Architecture

The modernized EventService is a standalone solution with clean separation of concerns:

```
EventService/
├── EventService.Api/          # ASP.NET Core Web API (.NET 8)
│   ├── Controllers/
│   │   └── EventsController.cs
│   ├── Program.cs
│   ├── appsettings.json
│   └── EventService.Api.csproj
│
├── EventService.Core/         # Business logic
│   ├── Services/
│   │   ├── IEventService.cs
│   │   └── EventService.cs
│   └── EventService.Core.csproj
│
├── EventService.Data/         # EF Core 8 data access
│   ├── EventServiceDbContext.cs
│   ├── Repositories/
│   │   ├── IEventRepository.cs
│   │   ├── EventRepository.cs
│   │   ├── PersonRepository.cs  (DB methods only)
│   │   ├── Repository.cs
│   │   └── UnitOfWork.cs
│   └── EventService.Data.csproj
│
├── EventService.Model/        # Clean POCO entities
│   ├── Event.cs
│   ├── Pattern.cs
│   ├── Session.cs
│   ├── Attendance.cs
│   ├── Registration.cs
│   ├── EventMaxCount.cs
│   ├── EventType.cs
│   ├── Person.cs
│   ├── Role.cs
│   ├── PatternType.cs
│   ├── BaseEntity.cs
│   └── EventService.Model.csproj
│
├── EventService.Tests/        # xUnit + Moq + EF Core InMemory
│   ├── Unit/
│   │   ├── EventServiceTests.cs
│   │   └── EventRepositoryTests.cs
│   ├── Integration/
│   │   └── EventsControllerIntegrationTests.cs
│   ├── Helpers/
│   │   └── TestDataSeeder.cs
│   └── EventService.Tests.csproj
│
├── Dockerfile                 # Multi-stage Linux container
├── docker-compose.yml         # API + SQL Server 2022
└── EventService.sln
```

```mermaid
graph TD
    subgraph "EventService.Api (.NET 8)"
        A["EventsController<br/>(ControllerBase)"]
    end

    subgraph "EventService.Core"
        B["EventService : IEventService"]
    end

    subgraph "EventService.Data (EF Core 8)"
        C["UnitOfWork : IUnitOfWork"]
        D["EventRepository : IEventRepository"]
        E["PersonRepository (DB only)"]
        F["Repository&lt;T&gt;"]
        G["EventServiceDbContext<br/>(DbContext)"]
    end

    subgraph "EventService.Model"
        H["Clean POCOs<br/>(Event, Pattern, Session,<br/>Attendance, Registration, etc.)"]
    end

    subgraph "Infrastructure"
        I["SQL Server 2022<br/>(Containerized, SQL Auth)"]
        J["Docker Container<br/>(Linux, non-root)"]
    end

    A -->|DI| B
    B -->|DI| C
    C --> D
    C --> E
    C --> F
    D --> G
    E --> G
    F --> G
    G --> I
    A --> J
    G -.-> H
```

**Key improvements:**
- **Dependency injection** throughout — `IEventService`, `IUnitOfWork`, `IEventRepository` registered in the DI container.
- **EF Core 8 Code-First** — No EDMX, no T4 templates, no ObjectContext. Clean `DbContext` with fluent configuration.
- **System.Text.Json** — Replaces Newtonsoft.Json 6.0.4; built into ASP.NET Core, better performance, fewer CVEs.
- **Swagger/OpenAPI** — Auto-generated API documentation.
- **Linux container** — Multi-stage Dockerfile, non-root user, health checks.
- **SQL Authentication** — No Windows Auth dependency; connection string uses SQL Auth credentials passed via environment variables.

### 3.3 Technology Migration Map

| Layer | Current | Modernized To |
|---|---|---|
| **Runtime** | .NET Framework 4.5.2 | .NET 8 (LTS) |
| **API Framework** | ASP.NET Web API 5.2.3 (`ApiController`) | ASP.NET Core Web API (`ControllerBase`) |
| **MVC Framework** | ASP.NET MVC 5.2.3 (`Controller`) | ASP.NET Core MVC (or API-only for this slice) |
| **JSON Serializer** | Newtonsoft.Json 6.0.4 | System.Text.Json |
| **ORM** | Entity Framework 6.1.3 (EDMX + Code First hybrid) | EF Core 8 (Code-First only) |
| **DB Context** | `dELSO3AEntities` (ObjectContext) / `ELSOContext` (DbContext) | `EventServiceDbContext` (EF Core DbContext) |
| **Database** | SQL Server 2012 (EOL) | SQL Server 2022 (containerized) |
| **Container** | None (IIS Express on Windows) | Linux Docker container (multi-stage build) |
| **Testing** | MSTest (smoke tests only) | xUnit + Moq + EF Core InMemory + WebApplicationFactory |
| **Authentication** | Windows Authentication (Integrated Security) | TODO: API key / OAuth 2.0 / OIDC placeholder |
| **DI Container** | None (manual `new` instantiation) | Built-in ASP.NET Core DI |
| **Configuration** | `ConfigurationManager` + `Web.config` | `IConfiguration` + `appsettings.json` + environment variables |
| **API Documentation** | None | Swagger / OpenAPI via Swashbuckle |
| **Logging** | None (or minimal) | `ILogger<T>` + structured logging |
| **Health Checks** | None | ASP.NET Core Health Checks middleware |

---

## 4. Modernization Plan (Detailed Steps)

### 4.1 Create .NET 8 Solution Structure

Create a new `EventService/` directory at the repository root containing an SDK-style solution with five projects, all targeting `net8.0`:

```bash
EventService/
├── EventService.sln
├── EventService.Api/          (web host, controllers, DI, middleware)
├── EventService.Core/         (business logic, service interfaces)
├── EventService.Data/         (EF Core DbContext, repositories)
├── EventService.Model/        (POCO entity classes)
└── EventService.Tests/        (xUnit test project)
```

Project references follow the same unidirectional dependency chain as the monolith:
- `EventService.Api` references `Core`, `Data`, `Model`
- `EventService.Core` references `Data`, `Model`
- `EventService.Data` references `Model`
- `EventService.Model` has no project references
- `EventService.Tests` references `Api`, `Core`, `Data`, `Model`

### 4.2 Migrate Entity Models (EventService.Model)

Port entity classes from `ELSO.Model/` as clean POCOs with EF Core data annotations:

- **Entities to port:** `Event`, `Pattern`, `Session`, `Attendance`, `Registration`, `EventMaxCount`, `EventType`, `Person`, `Role`, `PatternType`, `BaseEntity`
- **Preserve all `[Table("...")]` and `[Column("...")]` attributes** to maintain exact database table/column mappings (e.g., `[Table("EVNT")]`, `[Column("EVNT_UID")]`)
- **Remove EDMX/T4 dependencies** — No `ELSO3A.edmx`, `ELSO3A.tt`, or `ELSO3A.Context.tt` in the new project
- **Remove `System.Data.Entity` references** — Replace with `System.ComponentModel.DataAnnotations` and `System.ComponentModel.DataAnnotations.Schema` (which are the same in EF Core)
- **Eliminate `oldSchema/` classes** — Only port the current, authoritative entity definitions

### 4.3 Migrate Data Layer (EventService.Data)

#### 4.3.1 Create EventServiceDbContext

- New `EventServiceDbContext` class extending `Microsoft.EntityFrameworkCore.DbContext`
- Define `DbSet<T>` properties for all entities
- Configure column mappings in `OnModelCreating` using Fluent API (supplement data annotations where needed)
- Connection string injected via `IConfiguration` and passed through `DbContextOptions<EventServiceDbContext>`

#### 4.3.2 Port Repositories

- **EventRepository** — Port all methods from `ELSO.Data/Repositories/EventRepository.cs`:
  - `GetAllEvents`, `GetEventById`, `GetUpcomingMeetings`, `GetPastMeetings`, `GetEventByDate`
  - `GetAttendees`, `GetAllAttendees`, `GetRegisterees`, `GetAllRegisterees`, `GetOrganizers`
  - `SignIn`, `Register`, `Unregister`, `IsSignedIn`, `IsRegister`, `registrationCount`
  - `deleteEvent`
- **PersonRepository** — Port **DB methods only** (no `GetFromGAL`)
- **Repository\<T\>** — Port the generic base repository (`Get`, `Insert`, `Update`, `Delete`)
- **UnitOfWork** — Port as `IUnitOfWork` / `UnitOfWork` with constructor injection of `EventServiceDbContext`

#### 4.3.3 EF6 to EF Core Adaptations

- Replace `DbEntityEntry` with EF Core's `EntityEntry`
- Replace `DbContext.Set<T>().Local` patterns if present
- Adapt `Include()` calls to use EF Core's `Microsoft.EntityFrameworkCore` namespace
- Replace `ConfigurationManager.ConnectionStrings[...]` with injected `IConfiguration`

### 4.4 Migrate Business Logic (EventService.Core)

- Port `IEventService` interface and `EventService` implementation from `ELSO.Services/`
- **Replace `new UnitOfWork()` with constructor injection** — Accept `IUnitOfWork` via constructor parameter
- All public methods remain unchanged in signature to preserve API compatibility:
  - `GetAll()`, `GetEventByUID(int)`, `GetPastEvents()`, `UpcomingMeetings()`
  - `GetEventByDate(DateTime)`, `Save(Event)`, `SignIn(...)`, `IsSignedIn(...)`
  - `Register(...)`, `IsRegister(...)`, `Unregister(...)`, `deleteEvent(int)`

### 4.5 Create ASP.NET Core Web API (EventService.Api)

#### 4.5.1 Port EventsController

- Migrate from `ApiController` (Web API 5.2.3) to `ControllerBase` (ASP.NET Core)
- Preserve the existing route structure (`api/Events/...`)
- Replace `IHttpActionResult` with `IActionResult` / `ActionResult<T>`
- Replace `new EventService()` with constructor-injected `IEventService`

#### 4.5.2 Configure Program.cs

- Register DI services: `IEventService`, `IUnitOfWork`, `IEventRepository`, `EventServiceDbContext`
- Configure `System.Text.Json` serialization options (camelCase, reference handling)
- Add Swagger/OpenAPI via Swashbuckle
- Configure CORS policy
- Add health checks middleware (`/health` endpoint)
- Configure HTTPS redirection and security headers

#### 4.5.3 Create appsettings.json

- SQL Auth connection string (no Integrated Security)
- All sensitive values externalized via environment variables — **never plaintext secrets in config files**

### 4.6 Add Dockerfile

Multi-stage build targeting Linux:

```dockerfile
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore
RUN dotnet publish EventService.Api -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Non-root user (STIG requirement)
USER app

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "EventService.Api.dll"]
```

### 4.7 Add docker-compose.yml

```yaml
services:
  eventservice-api:
    build:
      context: ./EventService
      dockerfile: Dockerfile
    ports:
      - "8080:8080"
    environment:
      - ConnectionStrings__EventServiceDb=Server=eventservice-db;Database=ELSO;User Id=sa;Password=${SA_PASSWORD};Encrypt=True;TrustServerCertificate=True
    depends_on:
      eventservice-db:
        condition: service_healthy

  eventservice-db:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      - ACCEPT_EULA=Y
      - SA_PASSWORD=${SA_PASSWORD}
    ports:
      - "1433:1433"
    volumes:
      - eventservice-data:/var/opt/mssql
    healthcheck:
      test: /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$${SA_PASSWORD}" -Q "SELECT 1" -C || exit 1
      interval: 10s
      timeout: 5s
      retries: 5

volumes:
  eventservice-data:
```

---

## 5. Testing Plan

### 5.1 Test Project Setup

**Project:** `EventService.Tests` (xUnit)

**NuGet packages:**
- `xunit` + `xunit.runner.visualstudio`
- `Moq`
- `Microsoft.EntityFrameworkCore.InMemory`
- `Microsoft.AspNetCore.Mvc.Testing`
- `FluentAssertions`

**Directory structure:**
```
EventService.Tests/
├── Unit/
│   ├── EventServiceTests.cs
│   └── EventRepositoryTests.cs
├── Integration/
│   └── EventsControllerIntegrationTests.cs
└── Helpers/
    └── TestDataSeeder.cs
```

### 5.2 Unit Tests — EventService (Business Logic)

Test class: `EventServiceTests.cs`  
Dependencies mocked: `IUnitOfWork`, `IEventRepository`, `IPersonRepository`

| # | Test Case | Assertion |
|---|-----------|-----------|
| 1 | `GetAll_ReturnsMappedEvents` | Returns list from `EventRepository.GetAllEvents()` |
| 2 | `GetEventByUID_ValidId_ReturnsCorrectEvent` | Returns event matching the provided UID |
| 3 | `GetEventByUID_NonExistentId_ReturnsNull` | Returns `null` for ID not in repository |
| 4 | `GetPastEvents_DelegatesAndReturnsResults` | Calls `EventRepository.GetPastMeetings()` and returns result |
| 5 | `UpcomingMeetings_DelegatesAndReturnsResults` | Calls `EventRepository.GetUpcomingMeetings()` and returns result |
| 6 | `GetEventByDate_DelegatesWithCorrectDateTime` | Passes the `DateTime` argument correctly to repository |
| 7 | `Save_NewEvent_IdZero_CallsInsertThenSave` | For `event.Id == 0`, calls `Insert()` then `Save()` on UnitOfWork |
| 8 | `Save_ExistingEvent_IdGreaterThanZero_CallsUpdateThenSave` | For `event.Id > 0`, calls `Update()` then `Save()` on UnitOfWork |
| 9 | `SignIn_DelegatesCorrectly_ReturnsTrueOnSuccess` | Calls `EventRepository.SignIn(...)` and returns `true` |
| 10 | `IsSignedIn_ReturnsCorrectBoolean` | Returns boolean from `EventRepository.IsSignedIn(...)` |
| 11 | `Register_DelegatesCorrectly_ReturnsEmptyStringOnSuccess` | Calls `EventRepository.Register(...)` and returns `""` on success |
| 12 | `IsRegister_ReturnsCorrectBoolean` | Returns boolean from `EventRepository.IsRegister(...)` |
| 13 | `Unregister_DelegatesCorrectly` | Calls `EventRepository.Unregister(...)` |
| 14 | `DeleteEvent_DelegatesCorrectly_ReturnsSuccessOrError` | Calls `EventRepository.deleteEvent(...)`, returns `"Success"` or error string |

### 5.3 Unit Tests — EventRepository (Data Access)

Test class: `EventRepositoryTests.cs`  
Uses: EF Core InMemory provider with `TestDataSeeder`

| # | Test Case | Assertion |
|---|-----------|-----------|
| 1 | `GetAllEvents_ReturnsEventsWithPatternsAndSessions` | Returns all events with `Include`d navigation properties populated |
| 2 | `GetEventById_ValidId_ReturnsCorrectEvent` | Returns the event matching the given ID |
| 3 | `GetEventById_NonExistentId_ReturnsNull` | Returns `null` |
| 4 | `GetUpcomingMeetings_FiltersWithin21DayWindow` | Returns only events with sessions starting between now and now+21 days |
| 5 | `GetPastMeetings_FiltersPastEvents` | Returns only events with sessions that have already ended |
| 6 | `GetEventByDate_FiltersByPatternStartDate` | Returns events whose pattern start date matches the given date |
| 7 | `GetAttendees_ReturnsPARTRoleOnly` | Returns only `Attendance` records with role code `PART` |
| 8 | `GetAllAttendees_ReturnsAllRoles` | Returns all `Attendance` records regardless of role |
| 9 | `GetRegisterees_ReturnsPARTRegistrations` | Returns only `Registration` records with role code `PART` |
| 10 | `GetAllRegisterees_ReturnsAllRegistrations` | Returns all `Registration` records |
| 11 | `GetOrganizers_ReturnsMDRTRole` | Returns only records with role code `MDRT` |
| 12 | `SignIn_CreatesAttendanceWithCorrectFields` | Inserts an `Attendance` record with correct event, person, session, and role |
| 13 | `SignIn_NullEventOrPerson_ReturnsFalse` | Returns `false` when event or person is null |
| 14 | `Register_UnderLimit_CreatesRegistration` | Inserts a `Registration` record when count is below `EventMaxCount` |
| 15 | `Register_AtMaxCount_ReturnsErrorMessage` | Returns an error string when registration count equals `EventMaxCount` |
| 16 | `Register_Organizer_BypassesMaxCount` | Organizers (role `MDRT`) can register even at max count |
| 17 | `Register_NoMaxCount_AllowsRegistration` | When no `EventMaxCount` record exists, registration proceeds |
| 18 | `Unregister_RemovesRecord` | Deletes the `Registration` record |
| 19 | `Unregister_NotFound_ReturnsError` | Returns error string when no matching registration exists |
| 20 | `IsSignedIn_ReturnsTrueWhenAttendanceExists` | Returns `true` when matching `Attendance` record exists |
| 21 | `IsSignedIn_ReturnsFalseWhenNoAttendance` | Returns `false` when no matching record |
| 22 | `IsRegister_ReturnsTrueWhenRegistrationExists` | Returns `true` when matching `Registration` record exists |
| 23 | `IsRegister_ReturnsFalseWhenNoRegistration` | Returns `false` when no matching record |
| 24 | `RegistrationCount_ReturnsCorrectMessageAtLimit` | Returns appropriate message when at capacity |
| 25 | `RegistrationCount_ReturnsCorrectMessageUnderLimit` | Returns appropriate message when under capacity |
| 26 | `DeleteEvent_RemovesAllRelatedEntitiesInOrder` | Deletes attendances, registrations, sessions, patterns, then the event |
| 27 | `DeleteEvent_NonExistentEvent_ReturnsError` | Returns error string for non-existent event ID |

### 5.4 Integration Tests — EventsController (API)

Test class: `EventsControllerIntegrationTests.cs`  
Uses: `WebApplicationFactory<Program>` with EF Core InMemory provider

| # | Test Case | Expected Status | Response Shape |
|---|-----------|-----------------|----------------|
| 1 | `GET /api/Events` | `200 OK` | JSON array of event objects |
| 2 | `GET /api/Events/{id}` (valid) | `200 OK` | Single event JSON object |
| 3 | `GET /api/Events/{id}` (invalid) | `404 Not Found` | Error response |
| 4 | `GET /api/Events/upcoming` | `200 OK` | JSON array filtered to next 21 days |
| 5 | `GET /api/Events/past` | `200 OK` | JSON array of past events |
| 6 | `POST /api/Events` (valid payload) | `201 Created` | Created event with ID |
| 7 | `POST /api/Events` (invalid payload) | `400 Bad Request` | Validation error details |
| 8 | `PUT /api/Events/{id}` (valid) | `200 OK` | Updated event |
| 9 | `DELETE /api/Events/{id}` (valid) | `200 OK` | Success message |
| 10 | `DELETE /api/Events/{id}` (invalid) | `404 Not Found` | Error message |

### 5.5 Test Data

**`TestDataSeeder` helper** seeds the EF Core InMemory database with a representative dataset:

- **Events (3+):**
  - Past event (sessions ended > 7 days ago)
  - Upcoming event (session within next 21 days)
  - Future event (session > 21 days out — should NOT appear in "upcoming")
- **Patterns:** One per event, with associated `PatternType`
- **Sessions:** One per pattern, with start/end times matching the event timing
- **Persons:** At least 3, with varying role codes (`PART`, `MDRT`)
- **Attendances:** Sign-in records linking persons to sessions with role codes
- **Registrations:** Pre-registration records linking persons to events with role codes
- **EventMaxCount:** At least one event with a max count configured (e.g., max 10 participants)
- **EventType:** Reference data for event categorization
- **Role:** Reference data (`PART` = participant, `MDRT` = moderator/organizer)

---

## 6. STIG Compliance

This section addresses relevant DISA Security Technical Implementation Guide (STIG) requirements for the modernized EventService. All items are marked as **Planned** since this is the assessment document — implementation will occur during the modernization work.

### 6.1 Application Security and Development STIG (V5R3)

#### V-222399 / SRG-APP-000014 — Cryptographic Protection of Data in Transit

> *The application must implement approved cryptographic mechanisms to protect the confidentiality of sensitive data in transit.*

**Plan:**
- Enforce HTTPS with TLS 1.2+ only in ASP.NET Core Kestrel configuration
- Disable HTTP and older TLS versions (TLS 1.0, TLS 1.1, SSL 3.0)
- Configure `UseHttpsRedirection()` middleware in `Program.cs`
- Set `HstsOptions` with `max-age=31536000; includeSubDomains`
- In container deployments, TLS may be terminated at the load balancer/ingress — document this architecture decision

#### V-222400 / SRG-APP-000015 — Cryptographic Protection of Data at Rest

> *The application must implement cryptographic protections for data at rest.*

**Plan:**
- Enable SQL Server Transparent Data Encryption (TDE) on the database
- Encrypt connection strings and sensitive configuration using .NET 8 Data Protection APIs or a secrets vault (e.g., Azure Key Vault, HashiCorp Vault) depending on deployment target
- **Never store secrets in `appsettings.json` in plaintext** — use environment variables or a secrets manager
- For containerized SQL Server, configure TDE during database initialization

#### V-222396 / SRG-APP-000033 — Approved Authorizations for Logical Access

> *The application must enforce approved authorizations for logical access.*

**Plan:**
- Add authentication/authorization middleware to the ASP.NET Core pipeline
- Even though Windows Authentication is being removed, the modernized service **must** implement an approved auth mechanism before production deployment
- Options under evaluation: OAuth 2.0 / OIDC, API key with proper validation, or certificate-based authentication
- Add `[Authorize]` attributes to all controller endpoints
- Implement role-based access control (RBAC) for administrative operations (e.g., delete event)
- **TODO:** Auth provider selection requires organizational policy decision — document as a prerequisite for production deployment

#### V-222432 / SRG-APP-000095 — Audit Records for Account Management Actions

> *The application must generate audit records for all account management actions.*

**Plan:**
- Implement structured logging using `ILogger<T>` with the built-in ASP.NET Core logging framework
- Optionally integrate Serilog for structured JSON output and sink flexibility
- Log the following events at a minimum:
  - All CRUD operations (create, update, delete events)
  - Authentication attempts (success and failure)
  - Registration and sign-in actions
  - Authorization failures (403 responses)
- Every log entry must include: **user identity**, **timestamp (UTC)**, **action performed**, **affected resource ID**, **source IP address**, **outcome (success/failure)**
- Example structured log entry:
  ```json
  {
    "timestamp": "2026-03-15T14:30:00Z",
    "level": "Information",
    "event": "EventDeleted",
    "userId": "john.doe",
    "resourceId": "EVNT-42",
    "sourceIp": "10.0.1.15",
    "outcome": "Success"
  }
  ```

#### V-222534 / SRG-APP-000225 — Protect Audit Logs from Unauthorized Modification

> *The application must protect audit logs from unauthorized modification.*

**Plan:**
- Write logs to a centralized logging service or append-only storage
- **Do not write logs to local files** that application code can modify
- In containerized deployments, stream logs to `stdout`/`stderr` for collection by the container orchestrator's logging driver (e.g., Kubernetes Fluentd/Fluent Bit, Docker logging driver)
- If a file-based fallback is needed, write to a volume mounted as read-only from the application's perspective
- Integrate with organizational monitoring infrastructure (e.g., Datadog, which is available in the staging environment)

#### V-222577 / SRG-APP-000266 — No Embedded Authentication Credentials

> *The application must not contain embedded authentication credentials.*

**Plan:**
- Remove all hardcoded connection strings, passwords, and API keys from source code and configuration files
- The existing codebase uses placeholder values like `[SERVERNAME]` which is acceptable for templates, but the modernized service must use:
  - **Docker secrets** for container deployments
  - **Environment variables** injected at runtime
  - **Secrets vault** (Azure Key Vault, HashiCorp Vault) for production
- `.gitignore` must exclude any local override files (e.g., `appsettings.Development.json` with real credentials)
- **Never commit real credentials** to the repository

#### V-222609 / SRG-APP-000295 — DOD-Approved Certificate Authorities

> *The application must use only DOD-approved certificate authorities.*

**Plan:**
- Configure TLS certificates from DOD-approved Certificate Authorities
- In containerized deployments, mount certificates as volumes rather than baking them into the image
- Configure Kestrel to use the provided certificate via `appsettings.json` or environment variables:
  ```json
  {
    "Kestrel": {
      "Certificates": {
        "Default": {
          "Path": "/certs/server.pfx",
          "Password": ""
        }
      }
    }
  }
  ```
- Certificate password must be provided via environment variable, not in config files

#### V-222607 / SRG-APP-000380 — Session Identifier Invalidation

> *The application must invalidate session identifiers upon logout.*

**Plan:**
- If session-based authentication is used, configure:
  - Session timeout: 15 minutes of inactivity (per STIG V-220630)
  - Secure cookie flags: `Secure`, `HttpOnly`, `SameSite=Strict`
  - Session regeneration after authentication
- If token-based authentication (JWT) is used:
  - Short-lived access tokens (15-minute expiry recommended)
  - Refresh token rotation with single-use enforcement
  - Token revocation endpoint for logout
- Configure ASP.NET Core cookie policy middleware accordingly

### 6.2 Container Platform STIG Considerations

| Requirement | Implementation Plan |
|---|---|
| **Image provenance** | Use only official Microsoft base images: `mcr.microsoft.com/dotnet/aspnet:8.0` and `mcr.microsoft.com/mssql/server:2022-latest`. Pin specific image digests in the Dockerfile for reproducibility and supply-chain integrity. |
| **Non-root user** | Run the container as a non-root user. Add `USER app` in the Dockerfile. The `aspnet:8.0` image already creates a non-root `app` user — leverage this. |
| **Minimal attack surface** | Use the smallest viable base image (the `aspnet:8.0` runtime image, not the `sdk:8.0` image). The multi-stage build ensures build tools, source code, and intermediate artifacts are not present in the runtime image. Do not install unnecessary packages. |
| **No secrets in images** | Do not bake secrets, connection strings, or certificates into Docker images. Pass all sensitive values via environment variables or Docker secrets at runtime. |
| **Read-only filesystem** | Where possible, mount the container's root filesystem as read-only (`read_only: true` in docker-compose) and use `tmpfs` for writable areas (`/tmp`, ASP.NET Core's data protection key directory). |
| **Resource limits** | Define CPU and memory limits in `docker-compose.yml` to prevent resource exhaustion. Example: `deploy.resources.limits.memory: 512M`, `deploy.resources.limits.cpus: '0.5'`. |
| **Health checks** | Add a `HEALTHCHECK` instruction in the Dockerfile and define health checks in `docker-compose.yml` pointing to the `/health` endpoint (using ASP.NET Core's `HealthChecks` middleware). |
| **Network segmentation** | Use Docker networks to isolate the API container from the database container. Only the API container should be exposed to the host network. |
| **Logging** | Do not write logs inside the container filesystem. Stream all logs to `stdout`/`stderr` for collection by the orchestrator. |

### 6.3 Database STIG Considerations (SQL Server)

| Requirement | Implementation Plan |
|---|---|
| **SQL Server version** | **SQL Server 2012 is EOL** and cannot be made STIG-compliant. Modernization to SQL Server 2022 (as specified in the plan) is **required**. |
| **Data-at-rest encryption** | Enable Transparent Data Encryption (TDE) for the ELSO database on SQL Server 2022. |
| **Authentication** | Use SQL Authentication with strong passwords (minimum 15 characters, complexity requirements) instead of Integrated Security for containerized deployments. The `sa` account should only be used for initial setup — create a dedicated application user. |
| **Least privilege** | Restrict the application database user to minimum necessary privileges. Do **not** use `sa` or `db_owner` for the application connection. Grant only: `SELECT`, `INSERT`, `UPDATE`, `DELETE` on application tables. |
| **Audit** | Enable SQL Server Audit for all database access. Configure audit to capture login events, failed logins, schema changes, and data modifications. |
| **Encrypted connections** | Enable TLS for SQL Server connections. Connection string must include `Encrypt=True;TrustServerCertificate=False` (in production — `TrustServerCertificate=True` only for local development with self-signed certs). |
| **Password rotation** | Implement a process for rotating the SQL Server application user password. In containerized deployments, this can be managed via secrets rotation in the orchestrator. |

### 6.4 STIG Compliance Checklist

| STIG ID | Requirement Summary | Status | Notes |
|---|---|---|---|
| V-222399 | Cryptographic protection of data in transit (TLS 1.2+) | **Planned** | Configure Kestrel HTTPS, disable old TLS versions |
| V-222400 | Cryptographic protection of data at rest | **Planned** | SQL Server TDE, Data Protection APIs for config |
| V-222396 | Approved authorizations for logical access | **Planned** | Auth middleware + `[Authorize]` attributes; auth provider TBD |
| V-222432 | Audit records for all account management actions | **Planned** | Structured logging with ILogger<T>, all CRUD/auth events |
| V-222534 | Protect audit logs from unauthorized modification | **Planned** | Stream to stdout/stderr, centralized log collection |
| V-222577 | No embedded authentication credentials | **Planned** | Env vars, Docker secrets, secrets vault; no plaintext in config |
| V-222609 | DOD-approved certificate authorities only | **Planned** | Mount DOD CA certs as volumes; configure Kestrel |
| V-222607 | Session identifier invalidation upon logout | **Planned** | Short-lived tokens, session timeout, secure cookie flags |
| V-220629 | Password complexity and MFA | **Planned** | Minimum 14 chars, complexity; MFA per org policy |
| V-220630 | Account lockout and session timeout | **Planned** | 5-attempt lockout, 15-minute inactivity timeout |
| V-220631 | Input validation (whitelist approach) | **Planned** | Model validation attributes, FluentValidation |
| V-220632 | Input sanitization (parameterized queries) | **Planned** | EF Core parameterized queries by default |
| V-220633 | Encryption at rest (AES-256) | **Planned** | SQL Server TDE with AES-256 |
| V-220634 | Encryption in transit (TLS 1.2+) | **Planned** | Same as V-222399 |
| V-220635 | Audit logging (JSON format) | **Planned** | Structured JSON logging for all security events |
| V-220641 | Security headers and generic error messages | **Planned** | HSTS, X-Frame-Options, CSP, X-Content-Type-Options; generic errors to clients |
| Container-001 | Official base images with pinned digests | **Planned** | `mcr.microsoft.com/dotnet/aspnet:8.0`, pinned digest |
| Container-002 | Non-root container user | **Planned** | `USER app` in Dockerfile |
| Container-003 | Minimal attack surface (multi-stage build) | **Planned** | SDK image for build only, runtime image for deployment |
| Container-004 | No secrets baked into images | **Planned** | Env vars / Docker secrets at runtime |
| Container-005 | Resource limits defined | **Planned** | CPU and memory limits in docker-compose |
| Container-006 | Health checks configured | **Planned** | `/health` endpoint + HEALTHCHECK instruction |
| DB-001 | SQL Server 2022 (not EOL 2012) | **Planned** | Containerized SQL Server 2022 |
| DB-002 | TDE enabled | **Planned** | Enable after database creation |
| DB-003 | Least-privilege application user | **Planned** | Dedicated user with table-level permissions only |
| DB-004 | Encrypted connections (TLS) | **Planned** | `Encrypt=True;TrustServerCertificate=False` in production |
| DB-005 | SQL Server Audit enabled | **Planned** | Capture logins, failures, schema changes, data modifications |

---

## 7. Files in Scope

### 7.1 Existing Files (Read-Only Reference — Not Modified)

These files in the legacy `ELSO/` directory are the source of truth for the port. They will be read during modernization but **not modified**:

**Controllers:**
- `ELSO/ELSO.Web/Controllers/EventsController.cs` — Web API controller (JSON endpoints)
- `ELSO/ELSO.Web/Controllers/EventController.cs` — MVC controller (HTML views)

**Services:**
- `ELSO/ELSO.Services/EventService.cs` — Business logic implementation
- `ELSO/ELSO.Services/IEventService.cs` — Service interface

**Data Access:**
- `ELSO/ELSO.Data/Repositories/EventRepository.cs` — Event data operations
- `ELSO/ELSO.Data/Repositories/IEventRepository.cs` — Repository interface
- `ELSO/ELSO.Data/Repositories/Repository.cs` — Generic base repository
- `ELSO/ELSO.Data/Repositories/PersonRepository.cs` — Person data operations
- `ELSO/ELSO.Data/Repositories/UnitOfWork.cs` — Unit of work pattern

**Entity Models:**
- `ELSO/ELSO.Model/Event.cs`
- `ELSO/ELSO.Model/Pattern.cs`
- `ELSO/ELSO.Model/Session.cs`
- `ELSO/ELSO.Model/Attendance.cs`
- `ELSO/ELSO.Model/Registration.cs`
- `ELSO/ELSO.Model/EventMaxCount.cs`
- `ELSO/ELSO.Model/EventType.cs`
- `ELSO/ELSO.Model/Person.cs`
- `ELSO/ELSO.Model/Role.cs`
- `ELSO/ELSO.Model/PatternType.cs`
- `ELSO/ELSO.Model/BaseEntity.cs`

**View Models:**
- `ELSO/ELSO.Web/ViewModel/EventViewModel.cs`
- `ELSO/ELSO.Web/ViewModel/PersonViewModel.cs`

**Views (reference only — not ported in this phase):**
- `ELSO/ELSO.Web/Views/Event/Index.cshtml`
- `ELSO/ELSO.Web/Views/Event/SignIn.cshtml`
- `ELSO/ELSO.Web/Views/Event/Create.cshtml`

**Scripts (reference only — not ported in this phase):**
- `ELSO/ELSO.Web/Scripts/ELSO/create.js`

### 7.2 New Files to Create (Modernized Service)

```
EventService/
├── EventService.sln
│
├── EventService.Api/
│   ├── EventService.Api.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   └── Controllers/
│       └── EventsController.cs
│
├── EventService.Core/
│   ├── EventService.Core.csproj
│   └── Services/
│       ├── IEventService.cs
│       └── EventService.cs
│
├── EventService.Data/
│   ├── EventService.Data.csproj
│   ├── EventServiceDbContext.cs
│   └── Repositories/
│       ├── IEventRepository.cs
│       ├── EventRepository.cs
│       ├── PersonRepository.cs
│       ├── Repository.cs
│       └── UnitOfWork.cs
│
├── EventService.Model/
│   ├── EventService.Model.csproj
│   ├── BaseEntity.cs
│   ├── Event.cs
│   ├── Pattern.cs
│   ├── Session.cs
│   ├── Attendance.cs
│   ├── Registration.cs
│   ├── EventMaxCount.cs
│   ├── EventType.cs
│   ├── Person.cs
│   ├── Role.cs
│   └── PatternType.cs
│
├── EventService.Tests/
│   ├── EventService.Tests.csproj
│   ├── Unit/
│   │   ├── EventServiceTests.cs
│   │   └── EventRepositoryTests.cs
│   ├── Integration/
│   │   └── EventsControllerIntegrationTests.cs
│   └── Helpers/
│       └── TestDataSeeder.cs
│
├── Dockerfile
└── docker-compose.yml
```

---

## 8. Out of Scope

The following items are **explicitly excluded** from this modernization phase:

| Item | Reason |
|---|---|
| **Active Directory integration** (`PersonService.getUserfromAD`) | Requires Windows-specific infrastructure; will be addressed in a future PersonService slice |
| **GAL service integration** (`PersonRepository.GetFromGAL`) | External HTTP dependency to SSA's Global Address List; not used by EventService |
| **Windows Authentication** | Being replaced with a modern auth mechanism (TBD); not needed for EventService API |
| **Frontend views** (AngularJS, jQuery pages) | Backend API only in this phase; frontend modernization is a separate workstream |
| **Other services** (`LKUPService`, `UserService`, `PersonService`) | Each will be modernized as separate vertical slices following the pattern established here |
| **Modification of existing `ELSO/` files** | The legacy codebase remains untouched; the modernized service is a parallel implementation |
| **Database schema changes** | The new EF Core models must map to the existing schema exactly; no migrations that alter table structure |
| **Production deployment** | This phase covers local development and containerized testing only; production deployment planning is a subsequent phase |

---

## 9. Risks and Mitigations

| # | Risk | Likelihood | Impact | Mitigation |
|---|------|------------|--------|------------|
| 1 | **Schema compatibility** — New EF Core models fail to map correctly to existing database tables | Medium | High | Preserve all `[Table]` and `[Column]` data annotations exactly as they appear in the legacy entities. Add integration tests that run against a real SQL Server 2022 container (not just InMemory provider) to validate schema mapping. |
| 2 | **Missing business logic in stored procedures/triggers** — Some logic may be embedded in the database layer, not visible in C# code | Medium | High | Review the database schema (stored procedures, triggers, computed columns, constraints) during migration. Document any database-side logic that must be preserved or replicated. |
| 3 | **EF6 to EF Core LINQ incompatibility** — Some EF6 LINQ patterns may not translate directly to EF Core | Low | Medium | Test all repository methods against the InMemory provider and a real SQL Server container. Review the [EF Core breaking changes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-8.0/breaking-changes) documentation. |
| 4 | **STIG compliance gaps** — Full STIG compliance requires organizational policy decisions | High | Medium | Document all decisions needed (CA selection, auth provider, logging infrastructure, secrets management) and mark as "Planned" in the checklist. These must be resolved before production deployment. |
| 5 | **Authentication provider not yet selected** — The legacy system uses Windows Auth; the modernized service needs a replacement | High | High | Implement an `[Authorize]` attribute placeholder and a configurable auth middleware. The specific provider (OAuth 2.0, OIDC, API key, cert-based) requires an organizational decision. Document this as a **hard prerequisite** for production. |
| 6 | **Data seeding for testing** — Legacy database may contain data patterns not anticipated by test data | Low | Low | Build the `TestDataSeeder` from actual database schema exploration. Include edge cases (null fields, maximum-length strings, zero counts). |
| 7 | **Connection string format change** — Moving from Integrated Security to SQL Auth may break assumptions in the data layer | Low | Medium | The new `EventServiceDbContext` uses `DbContextOptions` injected via DI. Connection string format is validated in integration tests against the SQL Server container. |
| 8 | **Container image supply chain** — Compromised base images could introduce vulnerabilities | Low | Critical | Pin specific image digests (not just tags) in the Dockerfile. Implement image scanning in CI/CD. Use only official Microsoft Container Registry (`mcr.microsoft.com`) images. |

---

## Appendix A: Reference Links

- [.NET 8 Migration Guide](https://learn.microsoft.com/en-us/dotnet/core/porting/)
- [EF Core 8 Documentation](https://learn.microsoft.com/en-us/ef/core/)
- [Porting from EF6 to EF Core](https://learn.microsoft.com/en-us/ef/efcore-and-ef6/porting/)
- [ASP.NET Core Web API Documentation](https://learn.microsoft.com/en-us/aspnet/core/web-api/)
- [DISA Application Security and Development STIG](https://public.cyber.mil/stigs/downloads/)
- [DISA Container Platform STIG](https://public.cyber.mil/stigs/downloads/)
- [DISA SQL Server 2022 STIG](https://public.cyber.mil/stigs/downloads/)
- [NIST SP 800-53 Security Controls](https://csrc.nist.gov/publications/detail/sp/800-53/rev-5/final)
- [ASP.NET Core Health Checks](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks)
- [Docker Security Best Practices](https://docs.docker.com/develop/security-best-practices/)
