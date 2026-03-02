# Legacy Modernization Assessment Report — EventService Vertical Slice

**Application:** ELSO (Electronic Sign-in Sheet Online)
**Agency:** Social Security Administration (SSA)
**Scope:** EventService vertical slice (API layer, business logic, data access, domain models, existing tests)
**Date:** 2026-03-02
**Classification:** Governance artifact — SSA Modernization Pipeline Review

---

## 1. Executive Summary

Per `README.md`:

> *"The Electronic Sign-in Sheet (ELSO) is a web-based application used to record meeting attendance. The ELSO application allows the creation of an electronic attendance record, saving time and resources by eliminating the need to manually record and transcribe attendance using paper sign-in sheets."*

### Current Technology Stack

Sourced from `ELSO/ELSO.Web/packages.config`:

- .NET Framework 4.5.2
- ASP.NET MVC 5.2.3
- Web API 5.2.3
- Entity Framework 6.1.3
- AngularJS 1.5.8
- jQuery 1.10.2
- Bootstrap 3.0.0
- Newtonsoft.Json 6.0.4
- iTextSharp 5.5.10
- Moment.js 2.17.1
- Windows Authentication, IIS, SQL Server

### Modernization Readiness Score: **2/5**

The codebase has clear layering but uses entirely EOL frameworks, no DI container, no meaningful test coverage, and multiple security gaps.

---

## 2. Use Case Analysis

### Use Case 1: Event CRUD

The flow is:

```
EventsController.Post(EventViewModel)       [ELSO.Web/Controllers/EventsController.cs]
  -> EventService.Save(Event)               [ELSO.Services/EventService.cs]
    -> EventRepository.Insert(Event)        [ELSO.Data/Repositories/EventRepository.cs, if Id == 0]
      -> _uow.Save()
        -> _context.SaveChanges()           [ELSO.Data/Repositories/UnitOfWork.cs]
```

Key details:

- `EventsController.Post()` (lines 156-274 of `ELSO.Web/Controllers/EventsController.cs`) constructs an `Event` with nested `Pattern`, `Session`, `Attendance` (role code `"MDRT"`), `Registration`, and `EventMaxCount` objects, then calls `_service.Save(newEvent)`.
- `EventService.Save()` (lines 27-45 of `ELSO.Services/EventService.cs`) branches on `evnt.Id > 0` to call `Update` or `Insert`, then calls `_uow.Save()`.
- `UnitOfWork.Save()` (lines 56-59 of `ELSO.Data/Repositories/UnitOfWork.cs`) calls `_context.SaveChanges()` on the shared `dELSO3AEntities` context.
- The `ETypeCode` is hardcoded to `"MTMG"` on event creation.
- A `PatternType` of `"One session, no recurrence"` is looked up or created.

### Use Case 2: Registration & Sign-In

- `EventRepository.SignIn()` (lines 198-224 of `ELSO.Data/Repositories/EventRepository.cs`) creates an `Attendance` record with `RoleCode = "PART"` against the first session of the event (note: hardcoded assumption that each event has one session).
- `EventController.SignIn(POST)` (lines 173-218 of `ELSO.Web/Controllers/EventController.cs`) calls `_service.IsSignedIn()` first as a duplicate guard, then calls `_service.SignIn()`.
- `EventViewModel.CreateViewModel()` (lines 84-138 of `ELSO.Web/ViewModel/EventViewModel.cs`) extracts `EventMaxCount` to populate `AttdMxCount` and counts `PART`-role registrations for `currentRegCount`.
- Max registration enforcement is handled via the `EventMaxCount` entity; moderators receive `RoleCode = "MDRT"` on both `Attendance` and `Registration` records.

---

## 3. Technology Inventory

| Library | Version | Status |
|---|---|---|
| .NET Framework | 4.5.2 | **EOL** |
| ASP.NET MVC | 5.2.3 | **EOL** |
| Web API | 5.2.3 | **EOL** |
| Entity Framework | 6.1.3 | Legacy (EF Core is current) |
| AngularJS | 1.5.8 | **EOL** (Dec 2021) |
| jQuery | 1.10.2 | **EOL** |
| Bootstrap | 3.0.0 | **EOL** |
| Newtonsoft.Json | 6.0.4 | Outdated (13.x current) |
| iTextSharp | 5.5.10 | Legacy (iText7 is current) |
| Moment.js | 2.17.1 | Deprecated |
| FontAwesome | 4.6.3 | Outdated |
| Microsoft.ApplicationInsights | 2.0.0 | Outdated |
| jQuery.Validation | 1.11.1 | Outdated |

Source: `ELSO/ELSO.Web/packages.config`

---

## 4. Architecture Analysis

### 6-Project Solution Structure

```
ELSO.Web          -> ELSO.Services -> ELSO.Data -> ELSO.Model
ELSO.DAL.Test     -> ELSO.Data, ELSO.Model
ELSO.Web.Tests    -> ELSO.Web
```

- `ELSO.Web.csproj` (lines 302-311) references only `ELSO.Model` and `ELSO.Services` directly.

### Repository / Unit of Work Pattern

- `UnitOfWork` (`ELSO.Data/Repositories/UnitOfWork.cs`, lines 10-54) instantiates `dELSO3AEntities` directly (no DI), and lazily wires `EventRepository`, `PersonRepository`, and `PatternTypeRepository`.

### Dual Controller Pattern

- **`EventController`** (`ELSO.Web/Controllers/EventController.cs`, lines 14-22): MVC 5 controller (`System.Web.Mvc.Controller`) — serves Razor views. 10 actions: `Index()`, `Past()`, `SignIn(id)`, `UpComing()`, `Create()`, `Create(POST)`, `addGuest()`, `SignIn(POST)`, `Register()`, `Unregister()`, `Edit()`, `Delete()`.
- **`EventsController`** (`ELSO.Web/Controllers/EventsController.cs`, lines 14-20): Web API 2 controller (`ApiController`) — serves JSON to AngularJS frontend. 13 endpoints: `Get()`, `PastEvents()`, `UpcomingMeetings()`, `GetEventByOrganizer()`, `Get(id)`, `AddOrganizer()`, `Post()`, `GetAttendees()`, `GetAllAttendees()`, `GetRegisterees()`, `GetAllRegisterees()`, `Put()`.
- Both controllers instantiate `EventService` directly with `new` (no DI container).

### EF6 DbContext

- `ELSOContext` (`ELSO.Data/ELSOContext.cs`, lines 11-70) has 17 `DbSet`s and 200+ lines of `OnModelCreating` Fluent API configuration.
- DbSets: `DailyReccurence`, `WeeklyReccurence`, `MonthlyReccurence`, `Daily`, `Event`, `EventMaxCount`, `EventType`, `Monthly`, `Registration`, `Person`, `PersonRole`, `Role`, `Attendance`, `Pattern`, `Session`, `PatternType`, `Weekly`.

### IEventService Interface Gap

- `IEventService` (`ELSO.Services/IEventService.cs`, lines 7-19) only declares: `GetEventByDate`, `GetPastEvents`, `GetEventByPerson`, `GetAllRegisterees`, `GetEventByUID`, `AddPersonToEvent`, `Save`, `IsSignedIn`, `SignIn`, `deleteEvent`.
- The `EventService` implementation has 21 methods total — `Register`, `IsRegister`, `Unregister`, `registrationCount`, `GetAttendees`, `GetAllAttendees`, `GetRegisterees`, `GetAllRegisterees` are **not declared in the interface**.

> **Risk Flag:** Methods not on the interface cannot be mocked for testing and indicate incomplete abstraction.

### T4-Generated Code Discrepancy

- `ELSO.Model` contains both a hand-written `Event.cs` and a T4-generated `EVNT.cs` (referenced in `ELSO.Model/ELSO.Model.csproj`, lines 136-142 via `ELSO3A.edmx`). The T4 version (`ELSO/ELSO.Model/EVNT.cs`, lines 44-56) includes `EventWebResources` and `EventDescription` not present in the hand-written version.

> **Risk Flag:** Dual model definitions create a maintenance risk and will cause ambiguity during migration.

---

## 5. Security Assessment (STIG/NIST 800-53)

| Finding | STIG ID | NIST Control | Evidence / Location |
|---|---|---|---|
| Windows Authentication via `User.Identity.Name.Split('\\')[1]` — hard dependency on Windows/AD | V-220629 | IA-2 | `ELSO.Web/Controllers/EventsController.cs`, lines 98-99 |
| `Convert.ToInt32(personId)` and `Convert.ToInt32(evntId)` used without `int.TryParse` validation — will throw unhandled `FormatException` on non-numeric input | V-220631 | SI-10 | `ELSO.Web/Controllers/EventController.cs`, lines 179-184 |
| No input sanitization on `EventName` or `Location` fields before database insert | V-220632 | SI-10 | `ELSO.Web/Controllers/EventsController.cs`, lines 252-264 |
| Swallowed exceptions — catch blocks re-throw without logging, or return generic messages | V-220641 | SI-11 | `ELSO.Services/EventService.cs`, lines 41-44 |
| No audit logging for authentication, registration, or sign-in events | V-220635 | AU-2 | Absence — no logging calls in `SignIn()` or `Register()` in `EventRepository.cs` |
| No security headers configured (X-Content-Type-Options, X-Frame-Options, CSP) | V-220641 | SI-11 | Absence — not found in project |
| Connection string in `Web.config` with placeholder values (not in environment variables or secrets store) | V-220633 | SC-28 | `ELSO.Web/Web.config` |

---

## 6. Migration Risk Matrix

| Component | Complexity | Estimated Effort |
|---|---|---|
| Old-style `.csproj` -> SDK-style (6 projects) | Low | 0.5 days/project |
| `packages.config` -> `PackageReference` | Low | 0.5 days |
| EF6 Fluent API (200+ lines in `ELSOContext`) -> EF Core | **High** | 5-8 days |
| `UnitOfWork` / `dELSO3AEntities` -> EF Core DI | **Medium** | 3 days |
| ASP.NET MVC 5 `EventController` (Razor views) -> ASP.NET Core | **Medium** | 3-4 days |
| Web API 2 `EventsController` (`ApiController`) -> ASP.NET Core API controllers | Low-Medium | 2 days |
| Windows Auth -> JWT/Cookie auth | **High** | 5+ days (Active Directory dependency) |
| Entity column mappings (`EVNT_UID`, `RCURPATRN`, `PRSRPRTCPN`, `PRERASGNT`, etc.) -> preserved in EF Core via annotations | Low | 1 day |
| AD/PersonService abstraction behind interface | **Medium** | 2-3 days |
| `.edmx` T4-generated code (`ELSO3A.edmx`) -> remove and consolidate with hand-written models | **Medium** | 2 days |

**Notes:**
- The `ELSOContext` has 17 `DbSet`s and extensive `OnModelCreating` Fluent API — highest-risk migration item.
- `ELSO.Model` entities use `[Table]`/`[Column]` annotations that are compatible with EF Core, but the `.edmx` file itself is not supported in EF Core.

---

## 7. Recommended Migration Path (EventService as .NET 8 Microservice)

### Phase 1 — Preparation (2 weeks)

1. Add all `EventService` methods to `IEventService` — `Register`, `IsRegister`, `Unregister`, `registrationCount`, `GetAttendees`, `GetAllAttendees`, `GetRegisterees`, `GetAllRegisterees` are currently missing from the interface (`ELSO.Services/IEventService.cs`).
2. Introduce DI container — remove `new EventService()` in `EventController.cs` (line 18) and `EventsController.cs` (line 17), and `new UnitOfWork()` in `EventService`.
3. Add `ILogger` to `EventService` methods — audit logging for `SignIn`, `Register`, `deleteEvent`.
4. Write unit tests with mocked `IEventRepository` before refactoring.

### Phase 2 — Data Layer Migration (3 weeks)

1. Create new `ELSO.Data.EfCore` project targeting .NET 8.
2. Port `ELSOContext` (17 DbSets) to `Microsoft.EntityFrameworkCore`, preserving all `[Table]`/`[Column]` annotations on `EVNT`, `PRSRPRTCPN`, `RCURPATRN`, `PRERASGNT`, etc.
3. Replace `dELSO3AEntities` context name with EF Core `DbContext` registered via DI.
4. Port `EventRepository` LINQ queries — `SignIn()` (with session traversal) and `deleteEvent()` (with cascading deletes) need careful testing.
5. Resolve the hand-written `Event.cs` vs. T4-generated `EVNT.cs` discrepancy — consolidate into a single canonical model.

### Phase 3 — Service Extraction (2 weeks)

1. Create `ELSO.EventService.Api` — a new ASP.NET Core 8 Web API project.
2. Move `EventService` and `IEventService` into it; expose as REST endpoints.
3. Replace `EventsController` (Web API 2) with ASP.NET Core controllers.
4. Configure Windows Auth via IIS NTLMAuth or migrate to JWT depending on SSA infrastructure direction.

### Phase 4 — Security Hardening (1 week)

1. Add `[Required]` and model validation attributes to all input DTOs (replace unguarded `Convert.ToInt32` calls with `int.TryParse`).
2. Add antiforgery middleware.
3. Add security response headers (`X-Content-Type-Options`, `X-Frame-Options`, `Content-Security-Policy`).
4. Move connection strings out of `Web.config` and into environment variables or a secrets store.

### Phase 5 — Decommission Legacy (1 week)

1. Remove `ELSO.Web` MVC controllers (`EventController`, `EventsController`).
2. Update AngularJS frontend to call new microservice endpoints (or plan replacement of AngularJS 1.5.8, which is EOL).
3. Archive `ELSO.DAL.Test` — the `MeetingTest.cs` `Save()` test (lines 30-51) is broken, referencing stale properties (`Category`, `CatetoryId`, `OrganizerId`, `Location`, `EventStartDate`, `EventEndDate`) that do not exist on the current `Event` model.
