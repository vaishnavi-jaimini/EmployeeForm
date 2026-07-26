# Employee Master — ASP.NET Core MVC

An Employee registration form with a management grid and a filtered report
screen. Built with **ASP.NET Core MVC (.NET 8)**, **Entity Framework Core**
and **SQL Server LocalDB**.

## How to run

```bash
cd "Employee Form"
dotnet run
```

Then open the URL printed in the console (e.g. `http://localhost:5140`).

- The database `EmployeeFormDb` is created automatically on first run in
  SQL Server LocalDB (`(localdb)\MSSQLLocalDB`). No manual DB setup needed.
- To point at a different server, edit `ConnectionStrings:Default` in
  `appsettings.json`.
- `db/schema.sql` documents the same schema as a plain T-SQL script.

## Requirements

- .NET 8 SDK
- SQL Server LocalDB (ships with Visual Studio / SQL Server Express)

## Project layout (layered — SoC / Repository + Service patterns)

```
Models/          Employee, Education            (domain entities)
Data/            AppDbContext                    (EF Core)
Repositories/    IEmployeeRepository + impl      (data access)
Services/        IEmployeeService + impl         (business rules)
ViewModels/      form & report DTOs + validation
Controllers/     EmployeeController, ReportController
Views/           Employee/Index, Report/Index
wwwroot/js/      employee.js, report.js          (client behaviour)
db/schema.sql    reference SQL script
```

## Requirement → implementation map

| Requirement | Where it is handled |
|---|---|
| Photo upload — PNG/JPG only, fixed display size | client guard in `employee.js`, server check in `EmployeeService.TryValidatePhoto`, fixed size via `.employee-photo` CSS |
| Employee code — auto generate | `EmployeeService.GenerateCodeAsync` → `EMP0001`, `EMP0002`… |
| Name — letters only (First/Middle/Last) | keypress/paste mask (JS) + `[RegularExpression("^[A-Za-z]+$")]` |
| DOB — no future date, 18+, calendar-only (not typed) | `IValidatableObject.Validate`, `<input type="date" max=…>`, `onkeydown=return false` |
| Age — read only, from DOB | computed in `employee.js` and `Employee.GetAge` |
| Gender — dropdown Male/Female | `<select>` + server check |
| Contact — numeric, 10 digits | input mask + `[RegularExpression(@"^\d{10}$")]` |
| Email — `@` and `.` validation | JS regex + `[EmailAddress]` |
| Education — Degree/Year/% multiple add, temporary grid | client grid in `employee.js`, posted as JSON, stored in `Educations` |
| Grid columns (SrNo, Code, Name, DOB, Age/Gender, Contact, Edit, Delete) | `Views/Employee/Index.cshtml` |
| No duplicate data | unique `ContactNo` index + name+DOB check in `EmployeeService` |
| Name, DOB, Contact mandatory | client + server `[Required]` |
| Mandatory fields marked with red star | `.req` span in the form |
| Mandatory alerts in pop-up | Bootstrap `#alertModal` |
| Report: from-date/to-date (Entry Date) | `ReportController` + `SearchAsync` |
| Report: name web service (Google-style) | `/Employee/SuggestNames` + autocomplete in `report.js` |
| Report: gender filter + edit button | `Report/Index.cshtml` (Edit deep-links to the form) |

## Unit tests

An **xUnit** test project lives in `tests/EmployeeForm.Tests/` (50 tests).

```bash
dotnet test
```

Coverage:

| Test class | What it verifies |
|---|---|
| `EmployeeServiceTests` | code generation (`EMP0001`…), sequential codes, entry-date stamping, education persistence, duplicate-contact & duplicate-person rejection, photo type/size validation, valid-photo save, update preserves code/entry-date, trimming/null middle name |
| `EmployeeValidationTests` | name letters-only, required fields, 10-digit contact, email (`@` + dot), future-DOB, under-18, exactly-18 boundary, gender values |
| `EmployeeRepositoryTests` | (EF Core InMemory) contact-exists + exclude-self, duplicate person, max code sequence, gender filter, inclusive date range, name search, autocomplete suggestions, delete |
| `EmployeeAgeTests` | age on/before/after birthday, leap-day birthday, full-name join |

The service is unit-tested against an in-memory fake repository; the repository
is integration-tested against the EF Core in-memory provider.

> Two issues surfaced by the tests were fixed in the app: the server email rule
> now requires a dot (matching the client), and name search/autocomplete is
> case-insensitive on every provider.

## Production readiness

| Area | What's in place |
|---|---|
| **Security headers** | CSP, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `Permissions-Policy`; `Server` header suppressed (`Middleware/SecurityHeadersMiddleware.cs`) |
| **Upload hardening** | Photo validated by **magic bytes** (real PNG/JPEG signature), not just extension/content-type; 2 MB cap; Kestrel + multipart request-size limits |
| **HTTPS** | HTTPS redirect + HSTS (production) |
| **Logging** | Serilog → console + daily rolling file under `logs/` (14-day retention); request logging |
| **Health** | `GET /health` returns app + database status (`AddDbContextCheck`) |
| **Errors** | Global exception handler, friendly status-code pages (`UseStatusCodePagesWithReExecute`), `ProblemDetails` |
| **DB schema** | **EF Core migrations** (`Migrations/`), applied on startup via `Database.Migrate()`; auto-seeds demo data into an empty DB |
| **Config / secrets** | Dev uses LocalDB in `appsettings.json`; **production reads the connection string from `ConnectionStrings__Default`** (env var / secret manager) — never hard-coded |
| **Performance** | Response compression (Brotli/Gzip), long-lived static-asset caching, `AsNoTracking` on read queries |
| **Reverse proxy** | Forwarded-headers middleware (works behind nginx/IIS/cloud LB) |

### Migrations

```bash
dotnet dotnet-ef migrations add <Name>   # add a migration (tool is pinned in .config/)
dotnet dotnet-ef database update         # apply (also applied automatically on startup)
```

### Run with Docker

The app is containerised with a multi-stage `Dockerfile`. LocalDB is Windows-only,
so the container uses a real SQL Server. `docker-compose.yml` wires both up:

```bash
docker compose up --build
# app on http://localhost:8080, SQL Server on localhost:1433
```

The connection string is injected into the container via the
`ConnectionStrings__Default` environment variable.

## Notes

- Validation is enforced on **both** the client (fast feedback / pop-ups) and
  the server (authoritative — defence in depth).
- Uploaded photos are stored under `wwwroot/uploads/` (git-ignored).
- Update the sample SA password in `docker-compose.yml` before any real use.
