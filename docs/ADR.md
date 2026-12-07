# CELD — Architecture Decision Records

## Document information

- Project: Campus Equipment Lending Desk (CELD)
- SRS baseline: v1.1.1
- Candidate revision: 299baf7
- Branch: srs-final-compliance

These records describe implemented engineering decisions.
Instructor approval is tracked separately where required.

## ADR-001 — Layered architecture

Status: Implemented

Context:
The application requires separation between presentation,
business rules and database operations.

Decision:
Maintain four principal components:

- CELD.Web: React and TypeScript presentation.
- CELD.Api: HTTP endpoints and security enforcement.
- CELD.Application: business entities and service contracts.
- CELD.Infrastructure: EF Core and persistence services.

Alternatives:
A single application containing UI, business logic and
database operations.

Consequences:
Improved separation of responsibilities and testability,
at the cost of additional project boundaries.

Requirements:
NFR-TEST-001, NFR-DOC-001.

## ADR-002 — PostgreSQL persistence

Status: Implemented; instructor approval pending.

Context:
The original implementation used SQL Server.
Azure eligibility and hosting resource limitations prevented
the intended deployment route.

Decision:
Use PostgreSQL through Npgsql and Entity Framework Core.
Use Neon for hosted relational persistence.

Alternatives:
SQL Server on Azure or SQL Server hosted on Railway.

Consequences:
Persistent relational storage within available resources.
Provider-specific migrations and constraints require care.
Free hosting availability is not guaranteed indefinitely.

Requirements:
DR-005, NFR-REL-001, NFR-DEP-001.

## ADR-003 — Server-validated cookie sessions

Status: Implemented.

Context:
The original client-side role mechanism was not a valid
authentication or authorization boundary.

Decision:
Use server-validated sessions with random session tokens,
hashed token storage, password hashing, expiration,
revocation and HttpOnly cookies.

Use SameSite Strict, Secure cookies in production,
origin validation and a required CSRF request header.

Alternatives:
Client-side role storage, bearer tokens and JWT sessions.

Consequences:
The browser does not need direct access to session tokens.
Server-side session revocation is supported.
Cookie authentication requires CSRF protection and careful
deployment configuration.

Production HTTPS cookie verification remains pending.

Implementation revisions:
bbe220d, e1eb5be.

Requirements:
FR-AUT-001 through FR-AUT-003,
NFR-SEC-001, NFR-SEC-002.

## ADR-004 — Server-side role and ownership enforcement

Status: Implemented.

Context:
Hidden buttons and protected browser routes cannot prevent
direct unauthorized API requests.

Decision:
Use authenticated server claims and authorization policies.
Derive Student identity from the authenticated session.
Restrict reservation creation and cancellation to Students.
Restrict pickup and return to Staff.
Return not-found responses for unauthorized ownership access.

Alternatives:
Trusting caller-supplied Student identifiers or UI controls.

Consequences:
Direct API calls cannot bypass the intended role boundary.
Additional negative-path tests are required.

Implementation revisions:
17ae8cf, 1bd222a.

Requirements:
BR-AUT-001 through BR-AUT-003, NFR-SEC-001.

## ADR-005 — Database-enforced reservation exclusivity

Status: Implemented.

Context:
Application-only availability checks can fail when two
Students reserve the same equipment concurrently.

Decision:
Use a PostgreSQL unique partial index allowing at most
one Reserved or CheckedOut reservation per Equipment Item.

Translate the relevant uniqueness violation into HTTP 409.

Alternatives:
Application-only checks, date-overlap exclusion constraints
and explicit database locking.

Consequences:
The database remains the final concurrency authority.
Different requested dates cannot bypass exclusivity.
The redundant exclusion constraint was removed after
CI exposed a database deadlock.

Implementation revisions:
6260415, 07ac9ef.

Verification:
Concurrent reservation tests passed for equal and
different requested dates.

Requirements:
BR-RES-001, BR-RES-002, NFR-REL-001.

## ADR-006 — Explicit reservation lifecycle

Status: Implemented.

Context:
Reservation and lending operations require controlled
state transitions and retained historical records.

Decision:
Represent the lifecycle using four explicit states:

- Reserved
- CheckedOut
- Returned
- Cancelled

Permit only the transitions defined by the SRS.
Preserve terminal records rather than deleting them.

Alternatives:
Physical deletion or independent Boolean status flags.

Consequences:
Invalid transitions can be rejected consistently.
Historical reservations remain available for inspection.

Implementation revision:
c7bccd4.

Requirements:
BR-RES-003, BR-RES-005, BR-RES-006, BR-RES-008.

## ADR-007 — Atomic audit history

Status: Implemented.

Context:
A successful reservation mutation without its history
event would create contradictory persistent records.

Decision:
Persist reservation changes and their corresponding
history events within the same EF Core SaveChanges
transaction.

Record the authenticated actor, event type, previous
status, resulting status and UTC timestamp.

Alternatives:
Separate audit writes or client-generated history.

Consequences:
A persistence failure can roll back the entire operation.
History supports accountability and troubleshooting.
Additional database storage is required.

Implementation revisions:
0dff310, 5065d00.

Verification:
Lifecycle audit tests and forced audit rollback passed.

Requirements:
BR-RES-004, DR-004, NFR-REL-002.

## ADR-008 — Authoritative equipment availability

Status: Implemented.

Context:
A separately maintained availability flag could become
inconsistent with reservation and lending records.

Decision:
Calculate availability from active reservations and
open lending transactions.

Refresh client data after reservation and lending actions.
Treat legacy open loans as unavailable for safety.

Alternatives:
A manually maintained availability Boolean.

Consequences:
Availability is derived from persisted state.
Queries must efficiently inspect relevant relationships.
Lost-response and stale-screen handling require verification.

Implementation revisions:
9fe3344, 394562b.

Requirements:
FR-CAT-001, BR-RES-007, DR-006.

## ADR-009 — Real relational integration testing

Status: Implemented.

Context:
In-memory database substitutes cannot reliably demonstrate
PostgreSQL constraints, concurrency and transaction rollback.

Decision:
Use xUnit, WebApplicationFactory and real PostgreSQL.
Use an isolated PostgreSQL service in GitHub Actions.
Guard test connections against production database access.

Alternatives:
Mock-only testing and EF Core InMemory testing.

Consequences:
Tests exercise real persistence semantics.
Database setup and isolation increase test complexity.

Verification:
63 local regression cases passed.
The additional SRS performance benchmark runs in CI.
Final CI artifact retention remains pending.

Requirements:
NFR-REL-001, NFR-TEST-001, NFR-PERF-001.

## ADR-010 — Split hosting and same-origin API routing

Status: Implemented locally; final deployment pending.

Context:
The frontend and API use separate hosting services.
Browser cookie authentication requires reliable routing.

Decision:
Use Vercel for the frontend, Railway for the API and
Neon for PostgreSQL.

Proxy frontend /api requests to the backend.
Use the Vite development proxy for local execution.
Keep secrets in environment configuration.

Alternatives:
A single hosting service or cross-origin bearer tokens.

Consequences:
Independent frontend and backend deployment is possible.
Proxy behavior and cookie forwarding must be verified.
Hosting quotas and service availability remain risks.

Implementation revision:
e1eb5be.

Requirements:
NFR-SEC-002, NFR-DEP-001.

## ADR-011 — Restrict functionality to approved requirements

Status: Implemented with remaining scope review.

Context:
Reservation quotas and lending quotas were previously
introduced without an approved requirement change.

Decision:
Remove unapproved quotas.
Do not introduce fees, expiration policies, renewals,
waitlists or automated penalties without approval.

Consequences:
Students may reserve multiple distinct available items.
Equipment monopolization remains a known business risk.
Legacy date fields and inventory management features
require final scope review.

Implementation revision:
6b65e81.

## ADR-012 — Safe API responses

Status: Implemented.

Context:
Unexpected exceptions and cached authenticated responses
could expose internal or private information.

Decision:
Use centralized exception handling with generic error
messages and diagnostic trace identifiers.

Apply Cache-Control: no-store to API responses.
Restrict CORS origins and rate-limit login attempts.

Alternatives:
Returning raw exceptions or relying on browser defaults.

Consequences:
Reduced accidental information exposure.
Detailed diagnostics remain server-side.
Complete error-contract consistency and production
rate-limiting behavior require further verification.

Implementation revisions:
0cc1eaf, 299baf7.

Verification:
Five response-security cases and one simulated exception
case passed. Full local regression: 63/63 passed.

Requirements:
FR-ERR-001, NFR-SEC-002.