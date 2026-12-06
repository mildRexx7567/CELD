# CELD — Equipment Lending and Reservation System

CELD is an academic web application for browsing equipment, reserving available items, and managing pickup and return operations.

## Release status

- **Live application:** https://celd.vercel.app
- **Production branch:** `deployment-postgresql`.
- **Application release revision:** `6e98ce6` (Vercel configuration encoding fix); functional code baseline `299baf7`.
- Production database: all 11 migrations applied; ten equipment items and three fictional accounts (one Staff, two Students).
- Local integration verification: 63/63 passed, excluding the local-only SRS performance test.
- Production manual verification: 46/46 checklist items reported successful by the project operator, including persistence after restarting Railway.
- Final CI artifact, exact deployment SHA evidence, detailed HTTPS cookie inspection and remaining acceptance evidence still need to be archived or verified.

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
git clone --branch deployment-postgresql https://github.com/mildRexx7567/CELD.git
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

The current release has 11 migrations and ten seeded equipment items in two categories. The final migration removes the redundant exclusion constraint; the active-reservation unique index remains in place.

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

The release contains 64 expected integration test cases, including authentication, cookie/CSRF security, public catalog, ownership, role permissions, lifecycle, audit rollback, referential integrity, concurrency, response security and performance. The latest local run passed 63/63 with the local-only SRS performance test excluded.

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
8. Repeat the relevant workflow on the deployed application and verify persistence after restart.

### Production verification results (December 5, 2026, Puerto Rico time)

| Manual checklist | Passed |
|---|---:|
| Public catalog and administrator access | 7/7 |
| Student1 reservation workflow | 8/8 |
| Student2 access and interface isolation | 5/5 |
| Staff pickup and return | 10/10 |
| Student cancellation and restored availability | 8/8 |
| Persistence after Railway restart | 8/8 |
| **Total** | **46/46** |

These are operator-confirmed manual checks, not automated test results or independent instructor acceptance. Direct cross-student API attacks, production concurrency, detailed cookie attributes, keyboard accessibility and all error-state scenarios were not separately verified by this production checklist.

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
| a4aec5e | Technical documentation and clean-clone build baseline |
| 6e98ce6 | Removed UTF-8 BOM from vercel.json; production API proxy returned HTTP 200 JSON |

The Pkcs update addressed advisories GHSA-846f-f764-76mx and GHSA-2fmv-rv2c-59x7. Final test artifacts and requirement-to-test traceability should be retained with the release documentation.

## Deployment and recovery

| Component | Platform / URL |
|---|---|
| Frontend | [Vercel](https://celd.vercel.app) |
| Backend | [Railway](https://celd-production.up.railway.app) |
| Health | [API status](https://celd-production.up.railway.app/api/status) |
| Database | Neon PostgreSQL |

The current application is operational on Vercel, Railway and Neon. Vercel `/api` rewrites forward requests to Railway, enabling same-origin browser cookie requests. Do not use preview deployments for isolated testing when their proxy targets production.

The production database was backed up to the Neon branch `backup-before-final-release` before migration. Preflight checks found no duplicate active reservations or orphaned references in the six checked relationships. All 11 migrations were subsequently confirmed applied. The second student account was initialized securely without overwriting existing accounts.

The first Vercel deployment failed with an invalid `vercel.json` error. Commit `6e98ce6` removed the UTF-8 BOM. A subsequent request to `https://celd.vercel.app/api/equipment` returned HTTP 200, `application/json`, `Cache-Control: no-store`, Railway response headers and all ten equipment records. Browser login and the production workflows listed above were then reported successful.

A clean clone of revision `a4aec5e` was restored and built, and the public catalog was exercised using the designated development database and temporary local port configuration. This was not an independent fresh-database setup or a clean-clone test of the later encoding fix.

The application release revision is `6e98ce6`; exact SHA evidence from both hosting dashboards and the final CI artifact remain to be archived. Documentation-only commits may follow this application revision.

Release procedure:

1. Confirm CI success, clean-clone build and target commit SHA; retain test artifacts.
2. Back up the production database and record the currently deployed revision.
3. Verify the production connection independently; inspect migration prerequisites and existing active reservations before applying any pending migrations. Do not run tests against production.
4. Initialize any required fictional accounts securely using the one-time `--seed-users` mechanism and existing student records. Disable seeding and remove temporary secrets afterward.
5. Deploy the approved application revision through the production branch. Railway uses the root Dockerfile; Vercel uses `src/CELD.Web` and its rewrite configuration. Keep PostgreSQL credentials in Railway secrets, never frontend variables or Git.
6. Verify both deployment revisions, HTTPS cookie attributes, CSRF, role isolation, complete reservation lifecycle, audit history and restart persistence.
7. Record results and release SHA. If a release fails, stop writes, assess schema compatibility, and restore the previous compatible application/database state from the backup if necessary. Do not blindly reverse migrations containing historical data.

## Troubleshooting

- API unavailable: check port 5091, database configuration and `/api/status`.
- Vercel invalid configuration: ensure `src/CELD.Web/vercel.json` is valid JSON saved as UTF-8 without BOM. Verify the deployed `/api/equipment` returns JSON rather than the SPA HTML.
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
- Production login and restart persistence were manually verified. Detailed HTTPS cookie attributes, final hosting SHA and CI artifact evidence, independent fresh-database setup, final accessibility review and instructor approval of the performance environment remain pending.
- Previous compiler warnings require identification; the latest local test build succeeded without reporting warnings. Full dependency/toolchain pinning and operational recovery drills remain improvement areas.

## Technical documentation

- [Requirements traceability matrix](docs/RTM.md)
- [Architecture decision records](docs/ADR.md)
- [Iterative hardening](docs/HARDENING.md)
- [AI usage and critical review](docs/AI-USAGE.md)
- [Release notes and recovery](docs/RELEASE-NOTES.md)

These supporting documents retain earlier candidate evidence and may require release-status updates. The README records the subsequent production checks.

Repository: https://github.com/mildRexx7567/CELD
