# CELD — Requirements Traceability Matrix

## Baseline and evidence

- SRS: v1.1.1.
- Candidate code revision: 299baf7.
- Branch: srs-final-compliance.
- Local integration tests: 63 passed, 0 failed, 0 skipped.
- Local test duration: 63.4 seconds.
- CI: successful run reported; exact final TRX and run URL pending.
- Production candidate validation: pending.

Status definitions:

- PASS: observed verification of the stated behavior.
- PARTIAL: some evidence exists, but verification is incomplete.
- PENDING: required verification has not been completed.

PASS does not imply instructor acceptance or production verification.

## Implementation location abbreviations

- API: src/CELD.Api/Program.cs
- APP: src/CELD.Application/
- INF: src/CELD.Infrastructure/
- WEB: src/CELD.Web/src/
- TEST: tests/CELD.Api.Tests/

Test names below refer to files under TEST.

## Functional requirements

| ID | Design and implementation location | Verification and observed result | Status | Revision |
|---|---|---|---|---|
| FR-AUT-001 | API auth/login; INF authentication services | AuthenticationTests; CookieSecurityTests; valid and invalid login verified | PASS | 299baf7 |
| FR-AUT-002 | API auth/logout; session revocation | AuthorizationTests.Logout_RevokesSession; CookieSecurityTests.Logout_RevokedCookieCannotBeReused | PASS | 299baf7 |
| FR-AUT-003 | WEB AuthContext, Navbar, protected routes | Manual student/staff navigation and refresh checks passed | PASS | 299baf7 |
| FR-CAT-001 | API equipment and availability; WEB CatalogPage | CatalogTests; anonymous catalog manual checks passed | PASS | 299baf7 |
| FR-CAT-002 | INF equipment filtering; WEB CatalogPage | CatalogTests.Search_IsCaseInsensitive; category, combined and empty-result tests passed | PASS | 299baf7 |
| FR-CAT-003 | Equipment description; WEB EquipmentDetailPage | CatalogTests.Equipment_ContainsDescription; Equipment_NotFound_Returns404; manual detail checks passed | PASS | 299baf7 |
| FR-RES-001 | API POST reservations; INF EfReservationService | ReservationOwnershipTests; Reservation_CreatedAt_MatchesAudit; manual creation passed | PASS | 299baf7 |
| FR-RES-002 | API reservation queries; WEB ReservationsPage | Student_OnlySeesOwnReservations; ownership and status-filter tests passed | PASS | 299baf7 |
| FR-RES-003 | API DELETE reservation; soft cancellation | Reservation_Cancel_PreservesAudit; non-owner cancellation rejected | PASS | 299baf7 |
| FR-RES-004 | API status filtering; WEB LendingPage | Reservation_StatusFilter_ReturnsMatchingItems; manual staff queue passed | PASS | 299baf7 |
| FR-RES-005 | API lending/checkout; INF EfLendingService | Reservation_CheckoutAndReturn_PreservesAudit; student checkout rejected | PASS | 299baf7 |
| FR-RES-006 | API lending return; INF EfLendingService | Reservation_CheckoutAndReturn_PreservesAudit; manual return passed | PASS | 299baf7 |
| FR-RES-007 | API reservation events; WEB reservation and lending history | Reservation_EventHistory_EnforcesOwnership; chronological history verified | PASS | 299baf7 |
| FR-ERR-001 | API validation, authorization and exception middleware | ExceptionSecurityTests; invalid status, missing item and conflict tests passed; uniform error body coverage incomplete | PARTIAL | 299baf7 |
| FR-ERR-002 | WEB catalog, reservation and lending feedback | Manual normal workflows passed; exhaustive failure and lost-response checks pending | PARTIAL | 299baf7 |

## Business rules

| ID | Design and implementation location | Verification and observed result | Status | Revision |
|---|---|---|---|---|
| BR-AUT-001 | Server session validation and authenticated claims | AuthenticationTests; CookieSecurityTests; spoofed student number rejected | PASS | 299baf7 |
| BR-AUT-002 | API ownership checks | ReservationOwnershipTests; cross-student read and cancellation denied | PASS | 299baf7 |
| BR-AUT-003 | API StaffOnly policy on lending operations | AuthorizationTests; lifecycle tests; student checkout denied; complete return denial matrix pending | PARTIAL | 299baf7 |
| BR-RES-001 | INF authoritative availability checks | ReservationLifecycleTests; unavailable equipment conflict; manual selector passed | PASS | 299baf7 |
| BR-RES-002 | PostgreSQL unique partial active-reservation index | ReservationConcurrencyTests; equal and different date cases passed | PASS | 299baf7 |
| BR-RES-003 | APP Reservation transitions; API role policies | ReservationLifecycleTests; illegal and repeated transitions rejected | PASS | 299baf7 |
| BR-RES-004 | INF reservation and audit persistence in one transaction | ReservationAuditTests.CreateReservation_WhenAuditFails_RollsBackReservation; lifecycle audit tests passed | PASS | 299baf7 |
| BR-RES-005 | Terminal statuses release equipment without deletion | Reservation_CheckoutAndReturn_PreservesAudit; Reservation_Cancel_PreservesAudit | PASS | 299baf7 |
| BR-RES-006 | State guards, concurrency tokens and transaction rollback | Lifecycle and rejected-reservation tests passed | PASS | 299baf7 |
| BR-RES-007 | Server-derived availability; WEB refresh after mutations | Manual availability and lending checks passed; lost-response scenarios pending | PARTIAL | 299baf7 |
| BR-RES-008 | Soft cancellation and restricted relationships | Lifecycle tests preserve records; UI exposes no reservation hard-delete action | PASS | 299baf7 |

## Data requirements

| ID | Design and implementation location | Verification and observed result | Status | Revision |
|---|---|---|---|---|
| DR-001 | Equipment entity, EF model and description migration | CatalogTests; ten seeded items and descriptions verified | PASS | 299baf7 |
| DR-002 | User entity, PasswordHasher and UserSeeder | Three provisioned accounts; authentication tests passed; final production seed pending | PARTIAL | 299baf7 |
| DR-003 | Reservation entity and CreatedAtUtc migration | Reservation_CreatedAt_MatchesAudit passed; legacy unknown timestamps disclosed | PARTIAL | 299baf7 |
| DR-004 | ReservationEvent entity and actor relationship | Lifecycle audit and rollback tests passed; legacy records not fabricated | PASS | 299baf7 |
| DR-005 | EF foreign keys and persistent PostgreSQL storage | Database_RejectsInvalidReservationReference passed; final release restart check pending | PARTIAL | 299baf7 |
| DR-006 | Availability computed from active reservations and open loans | Catalog and lifecycle availability checks passed | PASS | 299baf7 |

## Nonfunctional requirements

| ID | Design and implementation location | Verification and observed result | Status | Revision |
|---|---|---|---|---|
| NFR-SEC-001 | API authentication, role and ownership enforcement | AuthenticationTests; AuthorizationTests; ReservationOwnershipTests passed; full endpoint matrix pending | PARTIAL | 299baf7 |
| NFR-SEC-002 | HttpOnly sessions, SameSite, CSRF origin/header validation, secure production cookie | CookieSecurityTests; ResponseSecurityTests; ExceptionSecurityTests passed; deployed HTTPS cookie verification pending | PARTIAL | 299baf7 |
| NFR-REL-001 | PostgreSQL unique active-reservation index | ReservationConcurrencyTests: 2/2 passed against real PostgreSQL | PASS | 299baf7 |
| NFR-REL-002 | Atomic persistence and retained history | Audit rollback and lifecycle tests passed; final production restart check pending | PARTIAL | 299baf7 |
| NFR-USAB-001 | WEB labeled controls and textual status feedback | Manual workflow checks passed; systematic keyboard audit pending | PARTIAL | 299baf7 |
| NFR-PERF-001 | SrsPerformanceTests and PerformanceDataSeeder | Benchmark implemented for 50+ items and 100+ historical reservations; final TRX and instructor environment approval pending | PARTIAL | 299baf7 |
| NFR-TEST-001 | xUnit and ASP.NET Core integration tests with PostgreSQL | 63/63 local tests passed; CI green reported; final CI artifact pending | PARTIAL | 299baf7 |
| NFR-TEST-002 | Browser acceptance workflow | Manual reserve, pickup, return and cancellation completed; formal witnessed final acceptance pending | PARTIAL | 299baf7 |
| NFR-TRC-001 | docs/RTM.md | Requirement mapping prepared; final evidence review pending | PARTIAL | 299baf7 |
| NFR-DOC-001 | README and technical documentation | README revised; ADRs and independent clean-clone validation pending | PARTIAL | 299baf7 |
| NFR-CI-001 | .github/workflows/ci.yml | Intentional failure demonstrated at 159d3a3; recovery at f216386; final green reported; exact toolchain pinning review pending | PARTIAL | 299baf7 |

## Deployment requirement

| ID | Design and implementation location | Verification and observed result | Status | Revision |
|---|---|---|---|---|
| NFR-DEP-001 | Dockerfile, Vercel rewrites, Railway and Neon | Earlier release deployed at 4be8c56; candidate deployment, exact SHA, target approval and final acceptance pending | PENDING | 299baf7 |

## Acceptance criteria

| ID | Verification procedure and evidence | Status |
|---|---|---|
| AC-01 | Anonymous catalog, search, category, empty results, details and missing item; automated and manual checks passed | PASS |
| AC-02 | Student and staff login/logout, invalid credentials and revoked session tests; production cookie check pending | PARTIAL |
| AC-03 | Student reserves available equipment; competing reservation rejected; availability refreshed | PASS |
| AC-04 | Two concurrent students compete for one item; exactly one accepted and one controlled conflict | PASS |
| AC-05 | Cross-student list, detail and cancellation isolation tests passed | PASS |
| AC-06 | Owner cancellation preserves history and releases equipment | PASS |
| AC-07 | Staff queue and pickup verified; student checkout denied; explicit visitor pickup test pending | PARTIAL |
| AC-08 | Staff return releases equipment for another reservation | PASS |
| AC-09 | Repeated and illegal transitions rejected by lifecycle tests | PASS |
| AC-10 | Actor/time audit and forced rollback verified | PASS |
| AC-11 | Normal UI workflows verified; systematic keyboard and failure-state checks pending | PARTIAL |
| AC-12 | Local test execution recorded; final CI artifact and witnessed acceptance pending | PARTIAL |
| AC-13 | Updated README; independent clean clone pending | PARTIAL |
| AC-14 | Intentional CI failure followed by successful recovery demonstrated | PASS |
| AC-15 | Final candidate deployment, SHA and witnessed persistence check pending | PENDING |
| AC-16 | SRS benchmark implemented; final measured artifact and approved environment confirmation pending | PARTIAL |

## Evidence index

- E01: Local regression execution: 63 passed, 0 failed, 0 skipped.
- E02: Concurrency regression: 2 passed, 0 failed, 7.6 seconds.
- E03: Response cache security: 5 passed, 0 failed.
- E04: Simulated exception security: 1 passed, 0 failed.
- E05: Developer-reported manual catalog, authentication, reservation and lending checks.
- E06: GitHub Actions history: https://github.com/mildRexx7567/CELD/actions
- E07: Earlier production CI run: https://github.com/mildRexx7567/CELD/actions/runs/47537901713
- E08: Final candidate CI: green reported; exact run URL and TRX pending.
- E09: Final production acceptance: pending.

## Outstanding release verification

1. Retain final CI test results and measured performance evidence.
2. Complete keyboard, failure-state and missing authorization checks.
3. Validate README using a clean clone.
4. Confirm instructor approval of the deployment and test environments.
5. Deploy the final candidate and record exact source revisions.
6. Verify HTTPS cookies, both student accounts, staff operations and persistence.
7. Update this matrix with observed final acceptance results.

No pending or partially verified requirement is counted as fully accepted.