# CELD — Equipment Lending and Reservation System

CELD is an academic web application for browsing equipment, reserving available items, and managing pickup and return operations.

## Release status

- Release candidate: `srs-final-compliance` (code revision `299baf7`).
- Current production branch: `deployment-postgresql`; previous verified release: `4be8c56`.
- The candidate has passed 63 local integration tests and its CI workflow was reported green. The exact final CI test artifact must still be archived.
- Candidate production migration, HTTPS cookie verification, clean-clone verification and final deployment evidence remain pending.

## Architecture

```mermaid
flowchart TD
    A[React browser] --> B[Same-origin API proxy]
    B --> C[ASP.NET Core API]
    C --> D[Application rules and contracts]
    C --> E[Infrastructure services]
    E --> D
    E --> F[(PostgreSQL)]
```

| Project | Responsibility |
|---|---|
| CELD.Web | React 19, TypeScript, Bootstrap 5, Vite 8, Axios |
| CELD.Api | .NET 10 REST endpoints, session authentication, authorization and HTTP security |
| CELD.Application | Entities, business rules and service contracts |
| CELD.Infrastructure | EF Core 10, Npgsql, persistence and transactions |
| CELD.Api.Tests | xUnit integration tests using a real PostgreSQL database |

SQL Server provider support is retained, but the current migrations target PostgreSQL.

## Local setup (PowerShell)

Prerequisites: Git, .NET 10 SDK, Node.js 22.12+ within Node 22, npm, PostgreSQL 16 or compatible, and a PostgreSQL SQL client. The database user needs migration permissions, including permission to enable `btree_gist` for the historical migrations.

```powershell
git clone --branch srs-final-compliance https://github.com/mildRexx7567/CELD.git
cd CELD
dotnet restore CELD.slnx
dotnet build CELD.slnx
Push-Location src/CELD.Web
npm ci
npm run build
Pop-Location
```

Create a separate PostgreSQL database named `celd_dev`. Never use production for development or tests. Configure the connection in the backend terminal:

```powershell
$credential = Get-Credential -Message "Local development database credentials"
$b = [System.Data.Common.DbConnectionStringBuilder]::new()
$b.set_Item("Host", "localhost")
$b.set_Item("Port", "5432")
$b.set_Item("Database", "celd_dev")
$b.set_Item("Username", $credential.UserName)
$b.set_Item("Password", $credential.GetNetworkCredential().Password)
$env:ConnectionStrings__CELD = $b.get_ConnectionString()
$env:DatabaseProvider = "PostgreSQL"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Seed__Enabled = "false"
Remove-Variable credential,b
```

Install the EF CLI if absent (`dotnet tool install --global dotnet-ef --version 10.0.15`), or update an existing older global installation (`dotnet tool update --global dotnet-ef --version 10.0.15`).

```powershell
dotnet ef database update --project src/CELD.Infrastructure --startup-project src/CELD.Api
dotnet ef migrations list --project src/CELD.Infrastructure --startup-project src/CELD.Api
```

The candidate has 11 migrations and ten seeded equipment items in two categories. The final migration removes the redundant exclusion constraint; the active-reservation unique index remains in place.

### Initialize fictional accounts

Run this SQL against `celd_dev` using your PostgreSQL client:

```sql
INSERT INTO "Students" ("StudentNumber", "FirstName", "LastName", "Email")
VALUES ('999000001', 'Juan', 'Prueba', 'juan.prueba@example.com'),
       ('999000002', 'Ana', 'Prueba', 'ana.prueba@example.com')
ON CONFLICT ("StudentNumber") DO NOTHING;
```

```powershell
$env:Seed__Enabled = "true"
$env:Seed__StudentNumber = "999000001"
$env:Seed__Student2Number = "999000002"
$env:Seed__AdminPassword = (Get-Credential -UserName admin -Message "Choose staff password").GetNetworkCredential().Password
$env:Seed__StudentPassword = (Get-Credential -UserName student1 -Message "Choose student1 password").GetNetworkCredential().Password
$env:Seed__Student2Password = (Get-Credential -UserName student2 -Message "Choose student2 password").GetNetworkCredential().Password
dotnet run --project src/CELD.Api --no-launch-profile --urls http://localhost:5091
```

After successful initialization, stop the API with Ctrl+C and disable seeding. Existing accounts are not overwritten. Use distinct passwords and never commit them.

```powershell
$env:Seed__Enabled = "false"
Remove-Item Env:Seed__AdminPassword,Env:Seed__StudentPassword,Env:Seed__Student2Password -ErrorAction SilentlyContinue
dotnet run --project src/CELD.Api --no-launch-profile --urls http://localhost:5091
```

In a second terminal from the repository root:

```powershell
cd src/CELD.Web
npm run dev
```

Open http://localhost:5173. The Vite proxy forwards `/api` to port 5091; no `VITE_API_URL` setting is required. API health: http://localhost:5091/api/status.

## Security and roles

Passwords use ASP.NET Core PasswordHasher. Random session tokens are stored as SHA-256 hashes on the server. The browser receives an HttpOnly, SameSite=Strict cookie with an eight-hour lifetime and Secure enabled outside Development and Testing. Logout revokes the session. `/api/auth/me` validates identity on the server. Browser storage and navigation are not authorization boundaries.

Unsafe HTTP methods require an approved Origin and `X-CELD-CSRF: 1`. Login is rate limited; API responses use `Cache-Control: no-store`. Unexpected exceptions return a generic message and trace identifier instead of internal details.

| Operation | Visitor | Student | Staff |
|---|---|---|---|
| Browse/search equipment and details | Yes | Yes | Yes |
| Create reservation | No | Yes, own identity | No |
| View reservations and events | No | Own only | All |
| Cancel Reserved reservation | No | Owner only | No |
| Checkout / return | No | No | Yes |
| Student / equipment administration | No | No | Yes |

Student and equipment administration are retained legacy staff features, not required SRS scope. Student identity is derived from the validated session, not the supplied student number.

## Reservation lifecycle and persistence

```mermaid
stateDiagram-v2
    [*] --> Reserved: Student reserves
    Reserved --> CheckedOut: Staff pickup
    CheckedOut --> Returned: Staff return
    Reserved --> Cancelled: Owner cancels
    Returned --> [*]
    Cancelled --> [*]
```

Reserved and CheckedOut are active. An equipment item may have only one active reservation regardless of requested dates. A PostgreSQL partial unique index (`UX_Reservations_OneActivePerEquipment`) enforces this rule under concurrent requests. Open legacy loans also block availability. Unique lending indexes, foreign keys, status constraints and optimistic concurrency tokens protect persistence. Conflicts return HTTP 409. Returned and cancelled reservations remain in history.

Each successful transition records a ReservationEvent with reservation ID, actor user ID, event type, UTC timestamp, previous status and new status. State changes and events are saved atomically. The creation timestamp is taken from the Created event for historical records where available; unknown legacy timestamps are not invented. No new success event should be written for a rejected operation.

## API overview

| Method and path | Access / purpose |
|---|---|
| GET /api/status | Public health and database check |
| GET /api/equipment | Public catalog; optional name and categoryId |
| GET /api/equipment/{id} | Public equipment details |
| GET /api/equipment/availability | Public current availability |
| POST /api/auth/login | Credentials; sets session cookie |
| GET /api/auth/me | Authenticated identity |
| POST /api/auth/logout | Revoke session |
| GET /api/reservations | Own records or staff queue; optional status filter |
| GET /api/reservations/{id} | Owner or staff |
| GET /api/reservations/{id}/events | Authorized chronological history |
| POST /api/reservations | Student; equipmentItemId and valid UTC reservation dates |
| DELETE /api/reservations/{id} | Owner cancellation; soft state transition |
| GET /api/lending | Staff lending records |
| POST /api/lending/checkout | Staff; reservationId, equipmentItemId, studentNumber |
| POST /api/lending/{id}/return | Staff; lending transaction ID |

Expected error classes include 400 (validation), 401 (authentication), 403 (authorization/CSRF), 404 (missing or concealed non-owned resource), 409 (conflict), 429 (login rate limit), and generic 500 (unexpected failure). Not all legacy administration validation cases have dedicated tests.

## Automated verification

The candidate contains 64 expected integration test cases, including authentication, cookie/CSRF security, public catalog, ownership, role permissions, lifecycle, audit rollback, referential integrity, concurrency, response security and performance. The latest local run passed 63/63 with the local-only SRS performance test excluded.

Create a fresh local PostgreSQL database named `celd_test`. In a separate PowerShell terminal configure the connection using the same credential-builder procedure above, replacing `celd_dev` with `celd_test`. Set:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Testing"
$env:Seed__Enabled = "false"
$env:CELD_TEST_ADMIN_PASSWORD = (Get-Credential -UserName admin -Message "Test staff password").GetNetworkCredential().Password
$env:CELD_TEST_STUDENT_PASSWORD = (Get-Credential -UserName student1 -Message "Test student1 password").GetNetworkCredential().Password
$env:CELD_TEST_STUDENT2_PASSWORD = (Get-Credential -UserName student2 -Message "Test student2 password").GetNetworkCredential().Password
dotnet test tests/CELD.Api.Tests/CELD.Api.Tests.csproj --logger "trx;LogFileName=celd-tests.trx"
```

The local test initializer applies migrations and creates fictional fixtures. The connection guard permits only the designated development database or localhost/127.0.0.1 `celd_test`. Never point tests at production. For the designated remote development database only, with existing matching test accounts, exclude the local-only SRS performance test:

```powershell
dotnet test tests/CELD.Api.Tests/CELD.Api.Tests.csproj --filter "FullyQualifiedName!~SrsPerformanceTests"
```

### Performance

The SRS performance test seeds at least 50 equipment items and 100 historical reservations in isolated local PostgreSQL, warms up catalog and reservation-list endpoints, and checks ten sequential requests per endpoint against the 2-second target. A separate test checks 20 concurrent equipment requests against a provisional P95 target of 5 seconds. These are different tests. GitHub Actions provides the isolated PostgreSQL environment; instructor approval of that environment and final revision-specific performance evidence remain to be recorded. Results are not production SLAs.

### Manual end-to-end verification

1. Open the catalog without signing in; search, filter and inspect equipment details.
2. Sign in as student1; reserve an available item and confirm it becomes unavailable.
3. Sign in as student2 in a separate browser session; verify the item cannot be reserved again and student1's history cannot be accessed or cancelled.
4. Sign in as staff; locate the reservation in the pickup queue, checkout, locate it in the return queue and return it.
5. Verify the student history, chronological actor events and restored availability.
6. Create another reservation as a student and cancel it before pickup; verify history and availability.
7. Verify logout, page refresh, role restrictions, keyboard navigation and loading/empty/error states.
8. Repeat the relevant workflow on the deployed candidate and verify persistence after restart.

These are reproduction instructions, not a claim that every step has already been witnessed on the candidate production release.

## Continuous integration and iterative hardening

Workflow: `.github/workflows/ci.yml`. GitHub Actions runs on pushes, pull requests and manual dispatch, using PostgreSQL 16, .NET 10 and Node 22. It restores, builds, tests, uploads TRX evidence and builds the frontend using npm ci.

[CI execution history](https://github.com/mildRexx7567/CELD/actions)

| Revision | Evidence / change |
|---|---|
| 159d3a3 | Intentional CI failure: 18 passed, 1 failed |
| f216386 | Removed intentional failure; CI recovered |
| cc4a4b6 | Updated vulnerable transitive Pkcs dependency to 10.0.13 |
| 4be8c56 | Previous production release; 18 integration tests passed |
| c892b01 | CI exposed a concurrency deadlock involving redundant constraints |
| 07ac9ef | Removed redundant exclusion constraint and improved test cleanup |
| e1eb5be | Cookie sessions and CSRF protection |
| 3e27e5a | Staff pickup and return queues |
| 299baf7 | Safe exception responses and cache security; 63 local tests passed |

The Pkcs update addressed advisories GHSA-846f-f764-76mx and GHSA-2fmv-rv2c-59x7. Final test artifacts and requirement-to-test traceability should be retained with the release documentation.

## Deployment and recovery

| Component | Platform / URL |
|---|---|
| Frontend | [Vercel](https://celd.vercel.app) |
| Backend | [Railway](https://celd-production.up.railway.app) |
| Health | [API status](https://celd-production.up.railway.app/api/status) |
| Database | Neon PostgreSQL |

The previous production release was verified with login, reservation, pickup, return, cancellation and persistence checks. The new candidate is not yet deployed. The candidate uses Vercel `/api` rewrites to Railway, enabling same-origin browser cookie requests. Do not use preview deployments for isolated testing when their proxy targets production.

Release procedure:

1. Confirm CI success, clean-clone build and target commit SHA; retain test artifacts.
2. Back up the production database and record the currently deployed revision.
3. Verify the production connection independently; inspect migration prerequisites and existing active reservations before applying the five pending candidate migrations. Do not run tests against production.
4. Initialize the second student securely using the one-time `--seed-users` mechanism and existing student records. Disable seeding and remove temporary secrets afterward.
5. Deploy the approved candidate revision through the production branch. Railway uses the root Dockerfile; Vercel uses `src/CELD.Web` and its rewrite configuration. Keep PostgreSQL credentials in Railway secrets, never frontend variables or Git.
6. Verify both deployment revisions, HTTPS cookie attributes, CSRF, role isolation, complete reservation lifecycle, audit history and restart persistence.
7. Record results and release SHA. If a release fails, stop writes, assess schema compatibility, and restore the previous compatible application/database state from the backup if necessary. Do not blindly reverse migrations containing historical data.

## Troubleshooting

- API unavailable: check port 5091, database configuration and `/api/status`.
- Browser API errors: use `http://localhost:5173` and the Vite proxy; do not open the API as the frontend.
- Login failure: check seeded accounts and passwords, cookie settings, origin and CSRF header. Existing seeded passwords are not reset by rerunning the seeder.
- Migration errors: verify database target and permissions; use matching EF CLI/runtime versions.
- Locked build files on Windows: stop the running API before building.
- HTTP 409: refresh authoritative availability and reservation state before retrying.
- HTTP 500: retain the trace ID and inspect server logs privately; do not expose secrets.

## Known limitations and scope decisions

- Reservation date fields and legacy staff administration remain from the earlier implementation; the active-reservation rule does not depend on dates.
- Legacy records may lack creation timestamps, audit events or reservation associations.
- Quotas were removed to align with the current baseline; monopolization and abandoned pickups remain policy risks.
- Fees, penalties, waitlists, renewals, due dates, maintenance and notifications are not implemented baseline requirements. New policy requires stakeholder approval.
- Production HTTPS cookie behavior, final SHA evidence, clean-clone reproducibility, final accessibility review and instructor approval of the performance environment remain pending.
- Previous compiler warnings require identification; the latest local test build succeeded without reporting warnings. Full dependency/toolchain pinning and operational recovery drills remain improvement areas.

Repository: https://github.com/mildRexx7567/CELD
