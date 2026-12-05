# CELD — Equipment Lending and Reservation System

## Project Overview

CELD is a web-based equipment lending and reservation
management system designed for an academic environment.

The system allows students to reserve equipment and staff
members to manage equipment, students, reservations,
checkouts, and returns.

## System Architecture

CELD follows a layered architecture:

- CELD.Web: React frontend and user interface.
- CELD.Api: REST API, authentication, and authorization.
- CELD.Application: Business rules, entities, and contracts.
- CELD.Infrastructure: Database persistence and service implementations.
- CELD.Api.Tests: Automated integration tests.

```mermaid
flowchart TD
    A[React Frontend] --> B[ASP.NET Core REST API]
    B --> C[Application Layer]
    B --> D[Infrastructure Layer]
    D --> C
    D --> E[(PostgreSQL)]
```

## Technology Stack

| Component | Technology |
|---|---|
| Frontend | React 19 |
| Language | TypeScript |
| UI Framework | Bootstrap 5 |
| Build Tool | Vite 8 |
| HTTP Client | Axios |
| Backend | ASP.NET Core / .NET 10 |
| ORM | Entity Framework Core 10 |
| Database | PostgreSQL |
| Database Provider | Npgsql |
| Testing | xUnit |
| Continuous Integration | GitHub Actions |
| Frontend Hosting | Vercel |
| Backend Hosting | Railway |
| Database Hosting | Neon |

SQL Server provider support is retained, but the current
migration history targets PostgreSQL.

## Prerequisites

- Git
- .NET 10 SDK
- Node.js 22.12 or later within the supported Node 22 line
- npm
- PostgreSQL 16 or a compatible PostgreSQL instance
- Visual Studio Code (recommended)

## Installation

Clone the repository:

```powershell
git clone https://github.com/mildRexx7567/CELD.git
cd CELD
git switch deployment-postgresql
```

Restore backend dependencies:

```powershell
dotnet restore src/CELD.Api/CELD.Api.csproj
```

Install frontend dependencies:

```powershell
cd src/CELD.Web
npm ci
cd ../..
```

## Database Configuration

Create a PostgreSQL development database.

The database user must have permission to apply migrations
and enable the btree_gist extension.

Configure the backend using environment variables:

```powershell
$env:DatabaseProvider = "PostgreSQL"

$env:ConnectionStrings__CELD = "Host=localhost;Port=5432;Database=celd_dev;Username=YOUR_USER;Password=YOUR_PASSWORD"
```

Replace the placeholders with your own development database
credentials.

Never commit actual database passwords or production
connection strings to the repository.

Install the Entity Framework CLI if necessary:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
```

Apply the PostgreSQL migrations:

```powershell
dotnet ef database update --project src/CELD.Infrastructure --startup-project src/CELD.Api
```

The initial migration includes equipment categories and
sample equipment records.

## Development User Initialization

The development user seeder creates two accounts:

- admin: Staff role.
- student1: Student role.

Before running the seeder, the configured student number
must already exist in the Students table.

For a new development database, a fictional student can
be inserted using a PostgreSQL SQL client:

```sql
INSERT INTO "Students"
    ("StudentNumber", "FirstName", "LastName", "Email")
VALUES
    ('999000001', 'Juan', 'Prueba',
     'juan.prueba@example.com')
ON CONFLICT ("StudentNumber") DO NOTHING;
```

Configure the development seeder:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:Seed__Enabled = "true"
$env:Seed__StudentNumber = "999000001"

$adminCredential = Get-Credential -UserName "admin"
$studentCredential = Get-Credential -UserName "student1"

$env:Seed__AdminPassword = $adminCredential.GetNetworkCredential().Password
$env:Seed__StudentPassword = $studentCredential.GetNetworkCredential().Password

Remove-Variable adminCredential,studentCredential
```

Start the backend once to initialize the accounts.

Passwords are hashed before being stored in PostgreSQL.

The seeder does not overwrite existing accounts.

After initialization, stop the backend and disable seeding:

```powershell
$env:Seed__Enabled = "false"

Remove-Item Env:Seed__AdminPassword -ErrorAction SilentlyContinue
Remove-Item Env:Seed__StudentPassword -ErrorAction SilentlyContinue
```

Development seeding must not be enabled in production.

## Running the Application

### Run Backend

From the repository root:

```powershell
dotnet run --project src/CELD.Api --no-launch-profile --urls http://localhost:5091
```

Backend health endpoint:

http://localhost:5091/api/status

### Run Frontend

Open a second terminal from the repository root:

```powershell
cd src/CELD.Web

$env:VITE_API_URL = "http://localhost:5091/api"

npm ci
npm run dev
```

Default frontend URL:

http://localhost:5173

Use the accounts initialized during development setup.

## Authentication and Authorization

CELD implements server-side authentication using
cryptographically generated session tokens.

Security controls include:

- Password hashing using ASP.NET Core PasswordHasher.
- Cryptographically random session tokens.
- SHA-256 token hashes stored in the database.
- Session expiration after eight hours.
- Server-side session revocation during logout.
- Role-based endpoint authorization.
- Server-side reservation ownership enforcement.

Frontend role checks improve navigation but are not
considered a security boundary.

### Roles

| Operation | Staff | Student |
|---|---|---|
| View equipment | Yes | Yes |
| Create reservations | Yes | Yes |
| View all reservations | Yes | No |
| View own reservations | Yes | Yes |
| Manage students | Yes | No |
| Manage equipment | Yes | No |
| Checkout equipment | Yes | No |
| Return equipment | Yes | No |
| Cancel reservations | Yes | No |

Student identity is obtained from the authenticated session,
not trusted from the request body or query parameters.

Unauthorized requests are rejected by the API.

## Reservation Lifecycle

Reservations follow controlled state transitions.

```mermaid
stateDiagram-v2
    [*] --> Reserved
    Reserved --> CheckedOut
    CheckedOut --> Returned
    Reserved --> Cancelled
    Returned --> [*]
    Cancelled --> [*]
```

Invalid transitions are rejected.

Examples:

- Duplicate checkout.
- Duplicate return.
- Cancellation of checked-out equipment.
- Cancellation of an already cancelled reservation.

Cancelled and returned reservations are preserved rather
than physically deleted.

## Database Concurrency Control

PostgreSQL enforces reservation consistency using:

- A GiST exclusion constraint.
- The btree_gist extension.
- Timestamp range overlap detection.
- Valid reservation period constraints.
- Reservation status constraints.
- Unique indexes for active lending transactions.
- Optimistic concurrency tokens.

Overlapping active reservations for the same equipment
are rejected at the database level.

Reservation periods use half-open intervals, allowing
one reservation to begin when another ends.

Conflicting API requests return HTTP 409 Conflict.

## Audit Trail

Reservation events are stored in the ReservationEvents table.

Each event records:

- Event ID.
- Reservation ID.
- Authenticated actor user ID.
- Event type.
- UTC timestamp.
- Previous status.
- New status.

Supported events:

| Event | Previous Status | New Status |
|---|---|---|
| Created | None | Reserved |
| CheckedOut | Reserved | CheckedOut |
| Returned | CheckedOut | Returned |
| Cancelled | Reserved | Cancelled |

Reservation changes and their audit events are persisted
within the same database transaction.

If the audit operation fails, the associated reservation
change is rolled back.

Historical records created before audit tracking was
introduced do not contain reconstructed audit events.

## Automated Integration Testing

The project contains 18 automated integration tests.

| Category | Tests |
|---|---:|
| Authentication | 4 |
| Authorization and Sessions | 5 |
| Reservation Ownership | 4 |
| Database Concurrency | 1 |
| Reservation Lifecycle and Audit Trail | 2 |
| Transaction Rollback | 1 |
| Performance | 1 |
| Total | 18 |

Tests use the ASP.NET Core integration testing framework
and a real PostgreSQL database.

### Running Tests Locally

Create an isolated PostgreSQL database named celd_test.

Configure the test environment:

```powershell
$env:DatabaseProvider = "PostgreSQL"

$env:ConnectionStrings__CELD = "Host=localhost;Port=5432;Database=celd_test;Username=YOUR_USER;Password=YOUR_PASSWORD"

$env:CELD_TEST_ADMIN_PASSWORD = "Local_Test_Admin_2026!"
$env:CELD_TEST_STUDENT_PASSWORD = "Local_Test_Student_2026!"
$env:Seed__Enabled = "false"
```

Run the complete test suite:

```powershell
dotnet test tests/CELD.Api.Tests --logger "console;verbosity=normal"
```

The test initializer automatically applies migrations
and creates fictional students, users, and reservations
when using the isolated local test database.

Use a fresh test database for reproducible results.

The test connection validator blocks unapproved database
connections, including the production Neon endpoint.

## Performance Testing

The performance integration test sends 20 concurrent
authenticated equipment requests after a warm-up request.

Recorded development results:

| Metric | Result |
|---|---:|
| Concurrent Requests | 20 |
| Successful Requests | 20 |
| Success Rate | 100% |
| Average Response Time | 804.32 ms |
| P95 Response Time | 858.95 ms |
| Maximum Response Time | 864.23 ms |
| Throughput | 23.00 requests/sec |
| Total Execution Time | 0.87 seconds |

The provisional acceptance target is a P95 response
time below 5,000 milliseconds.

These measurements were collected against the development
integration environment on December 5, 2026.

They are not production load-test results or a formal SLA.

## Continuous Integration

GitHub Actions automatically:

1. Starts an isolated PostgreSQL service.
2. Restores backend dependencies.
3. Compiles the backend.
4. Initializes the test database.
5. Executes integration tests.
6. Uploads test results.
7. Installs frontend dependencies.
8. Compiles the frontend.

Workflow:

.github/workflows/ci.yml

CI execution history:

https://github.com/mildRexx7567/CELD/actions

### CI Failure Demonstration

Commit: 159d3a3

An intentionally failing test was introduced to demonstrate
that GitHub Actions detects test failures.

The execution reported 18 passing tests and one intentional
failure.

The temporary failing test was subsequently removed,
and the workflow completed successfully.

### Dependency Security

The vulnerable transitive dependency
System.Security.Cryptography.Pkcs 9.0.11 was updated
to version 10.0.13.

Related advisories:

- GHSA-846f-f764-76mx
- GHSA-2fmv-rv2c-59x7

Correction commit: cc4a4b6

GitHub Actions completed successfully after the update.

## Production Deployment

The enhanced CELD application was successfully deployed
and verified on December 5, 2026.

| Component | Platform | Status |
|---|---|---|
| Frontend | Vercel | Ready |
| Backend | Railway | Active |
| PostgreSQL Database | Neon | Operational |
| Continuous Integration | GitHub Actions | Passed |

### Public Endpoints

- Frontend: https://celd.vercel.app
- Backend: https://celd-production.up.railway.app
- Health: https://celd-production.up.railway.app/api/status

### Verified Release

Production branch: deployment-postgresql

Release SHA:

4be8c56355d7b2ac9e039337fa0d040e2c0df44c

Release commit:

Add secure one-time production user initialization

The Vercel production deployment displays commit 4be8c56.
The active Railway deployment displays the matching
commit message.

### Production Database

Before applying the production migrations, a Neon
backup branch was created.

All six migrations were successfully applied.
Existing equipment, student, and lending records
were preserved.

Production accounts were initialized using a secure
one-time command with externally supplied credentials.

Passwords are stored as hashes. Production credentials
must never be committed to the repository.

### Production Verification

| Verification | Result |
|---|---|
| API health endpoint | Passed |
| PostgreSQL connectivity | Passed |
| Administrator authentication | Passed |
| Student authentication | Passed |
| Unauthenticated equipment request | 401 Unauthorized |
| Student access to administrative endpoint | 403 Forbidden |
| Student access to equipment endpoint | 200 OK |
| Server-enforced reservation creation ownership | Passed |
| Reservation creation | Passed |
| Reserved to CheckedOut transition | Passed |
| CheckedOut to Returned transition | Passed |
| Reservation cancellation | Passed |
| Audit event verification | Passed |
| Persistence after backend restart | Passed |

### Production Audit Evidence

The following demonstration events were verified
in the production PostgreSQL database:

| Equipment | Event | Actor |
|---|---|---|
| LT-001 | Created | student1 |
| LT-001 | CheckedOut | admin |
| LT-001 | Returned | admin |
| LT-002 | Created | admin |
| LT-002 | Cancelled | admin |

Audit records include the reservation identifier,
actor identifier, UTC timestamp, previous status,
and resulting status.

Returned and cancelled reservations remain stored
as historical records.

The demonstration records remained available after
the backend service was restarted.

### Continuous Integration Evidence

Verified release test results:

- Total tests: 18
- Passed: 18
- Failed: 0
- Skipped: 0
- Backend compilation: successful
- Frontend compilation: successful
- Frontend dependency audit: zero reported vulnerabilities

Successful workflow:

https://github.com/mildRexx7567/CELD/actions/runs/47537901713

Test results artifact:

https://github.com/mildRexx7567/CELD/actions/runs/47537901713/artifacts/15939668105

### Hosting Limitations

CELD uses free-tier and trial hosting resources
for academic demonstration purposes.

Continued availability depends on provider quotas,
remaining trial credits, and service restrictions.

Production load testing and a formal service-level
agreement are outside the current verification scope.


## Known Limitations and Future Improvements

The following areas require further validation or
stakeholder approval:

- Reservation expiration and abandoned pickups.
- Maximum lending duration.
- Equipment monopolization policies.
- Equipment damage reporting.
- Maintenance and repair workflows.
- Operational error recovery.
- Database-level enforcement of student quota limits.
- Production CORS restrictions and login rate limiting.
- Legacy lending records without reservation associations.
- Production performance and extended reliability testing.
- Exact dependency version pinning for reproducible builds.

Policy changes involving penalties, fees, or new operational
restrictions require stakeholder approval.

## Repository

https://github.com/mildRexx7567/CELD

CELD is an academic software engineering project.

