# CELD — Code Review and Hardening Records

## Review information

- SRS: v1.1.1
- Candidate revision: 299baf7
- Branch: srs-final-compliance
- Review methods: source inspection, integration testing,
  manual browser verification and CI execution.

Severity classifications represent the development team's
technical assessment, not an external security audit.

## H-001 — Client-side authentication

Severity: Critical
Status: Corrected

Finding:
The original application trusted browser-stored user roles.

Risk:
A caller could manipulate client state or bypass navigation.

Correction:
Implemented server-validated sessions, password hashing,
session expiration and revocation.

Verification:
AuthenticationTests and AuthorizationTests passed.

Revision: bbe220d

## H-002 — Reservation ownership

Severity: High
Status: Corrected

Finding:
Caller-supplied Student identifiers could not be trusted.

Correction:
Derive Student identity from authenticated server claims.
Enforce ownership when reading or cancelling reservations.

Verification:
Cross-student isolation and identity-spoofing tests passed.

Revisions: 17ae8cf, 1bd222a

## H-003 — Concurrent reservations

Severity: High
Status: Corrected

Finding:
Application-level availability checks alone could permit
conflicting concurrent reservations.

Correction:
Enforce one active reservation per equipment item using
a PostgreSQL unique partial index.

Verification:
Concurrent requests with equal and different dates
produce one accepted reservation and one controlled conflict.

## H-004 — Redundant database constraint

Severity: High
Status: Corrected

Finding:
CI exposed a PostgreSQL deadlock involving the original
date-overlap exclusion constraint.

Correction:
Removed the redundant exclusion constraint while retaining
the unique active-reservation index.

Verification:
CI recovered after the correction.
Development migration was applied.
Both concurrency regression cases passed in 7.6 seconds.

Revision: 07ac9ef

## H-005 — Invalid reservation transitions

Severity: High
Status: Corrected

Finding:
Independent reservation and lending operations could
produce inconsistent lifecycle states.

Correction:
Implemented explicit reservation states and legal
transitions, concurrency checks and atomic updates.

Verification:
Lifecycle tests passed, including rejected transitions
and preservation of completed reservations.

Revision: c7bccd4

## H-006 — Incomplete audit persistence

Severity: High
Status: Corrected

Finding:
Reservation changes require corresponding history events.

Correction:
Persist reservation changes and audit events within
the same database transaction.

Verification:
Forced audit persistence failure rolled back reservation
creation. Actor and timestamp checks passed.

Revisions: 0dff310, 5065d00

## H-007 — Missing database relationships

Severity: High
Status: Corrected

Finding:
Some references were not enforced by database constraints.

Correction:
Added foreign keys, supporting indexes and restricted
deletion behavior.

Verification:
Invalid reference integration tests passed.
Development migration preflight found no orphan records.

Revision: 4a90fdd

## H-008 — Unapproved business restrictions

Severity: Medium
Status: Corrected; business risk remains

Finding:
Reservation and lending quotas were not part of the
approved requirement set.

Correction:
Removed the maximum reservation and lending quotas.

Verification:
A Student successfully reserved four distinct items
and checked out three through authorized Staff operations.

Remaining risk:
Equipment monopolization requires a future approved
business policy rather than an undocumented restriction.

Revision: 6b65e81

## H-009 — Vulnerable dependency

Severity: High
Status: Corrected

Finding:
A vulnerable System.Security.Cryptography.Pkcs dependency
was identified in the earlier SQL Server dependency chain.

Correction:
Added updated package references.

Verification:
Build and CI succeeded after the dependency update.

Revision: cc4a4b6

## H-010 — Browser session security

Severity: High
Status: Corrected locally; production verification pending

Finding:
Browser-accessible bearer tokens did not match the SRS
cookie-based session requirement.

Correction:
Implemented HttpOnly cookies, SameSite Strict, production
Secure configuration and server-side session revocation.
Added origin and custom-header CSRF validation.

Verification:
Ten dedicated cookie security tests passed.
Manual browser login, refresh and logout checks passed.

Remaining verification:
HTTPS cookie attributes and proxy behavior in production.

Revision: e1eb5be

## H-011 — Excessive CORS permissions and login attempts

Severity: Medium
Status: Mitigated

Finding:
The original API permitted unrestricted CORS origins
and lacked login rate limiting.

Correction:
Restricted allowed origins and added a fixed-window
login rate limiter.

Verification:
Regression tests passed.

Remaining verification:
Dedicated rate-limit testing and reverse-proxy client
identification in production.

Revision: 0cc1eaf

## H-012 — Unhandled server exceptions

Severity: High
Status: Corrected

Finding:
Unexpected exceptions could produce uncontrolled errors.

Correction:
Added centralized exception handling with a generic
message and diagnostic trace identifier.

Verification:
ExceptionSecurityTests confirmed HTTP 500, safe JSON,
a trace identifier and no internal exception disclosure.

Result: 1 passed, 0 failed.

Revision: 299baf7

## H-013 — Sensitive response caching

Severity: Medium
Status: Corrected

Finding:
API responses did not consistently prohibit caching.

Correction:
Added Cache-Control: no-store to API responses.

Verification:
ResponseSecurityTests covered public, authenticated,
unauthorized and missing-resource responses.

Result: 5 passed, 0 failed.

Revision: 299baf7

## H-014 — Stale equipment selection

Severity: Medium
Status: Corrected for normal workflows

Finding:
The reservation form could display unavailable equipment
as selectable.

Correction:
Filter reservation choices using server availability.
Refresh availability after reservation and cancellation.

Verification:
Seven manual selection and availability checks passed.

Remaining verification:
Failed refresh and lost-response scenarios.

Revision: 394562b

## H-015 — Staff workflow usability

Severity: Medium
Status: Corrected for normal workflows

Finding:
Pickup and return operations needed clearer queues
and accessible reservation history.

Correction:
Implemented separate pickup and return queues,
student and equipment details, status text,
history inspection and mutation feedback.

Verification:
Eighteen manual lending workflow checks passed.

Revision: 3e27e5a

## H-016 — Performance verification

Severity: Medium
Status: Implemented; final evidence pending

Finding:
The original performance test did not demonstrate the
specific SRS dataset and response-time requirements.

Correction:
Added a dedicated benchmark using at least 50 equipment
items and 100 historical reservations.

The benchmark warms up the application and checks catalog
and reservation list responses against the two-second bound.

Verification:
Earlier CI benchmark succeeded.
Final measured artifact and instructor approval of the
test environment remain pending.

## CI failure and recovery records

### CI-001 — Deliberately failing required check

Failing revision: 159d3a3
Observed result: 1 failed, 18 passed.

Recovery revision: f216386
Observed result: successful CI.

Purpose:
Demonstrate that required test failures are detected
by the automated pipeline.

### CI-002 — Actual concurrency defect

Failing revision: c892b01
Observed result: 2 failed, 56 passed.

Failure:
PostgreSQL deadlock and incomplete test cleanup.

Recovery revision: 07ac9ef

Correction:
Removed the redundant database constraint and improved
concurrent test cleanup.

Observed result:
CI recovered successfully.

Failed run:
https://github.com/mildRexx7567/CELD/actions/runs/47580446928

## Final local regression

Revision: 299baf7

Environment:
ASP.NET Core Testing environment with PostgreSQL
development database.

Results:

- Total: 63
- Passed: 63
- Failed: 0
- Skipped: 0
- Duration: 63.4 seconds

The dedicated SRS performance test is excluded from
this local execution and runs in isolated CI PostgreSQL.

Final candidate CI was reported green.
Exact run URL and retained TRX remain pending.

## Remaining risks and verification

- Instructor approval of alternative hosting and provider.
- Production HTTPS cookie and proxy verification.
- Final production migration and second Student setup.
- Complete authorization denial matrix.
- Consistent error representations across all endpoints.
- Keyboard accessibility and failure-state verification.
- Legacy reservations with unknown creation timestamps.
- Legacy date fields and inventory-management scope.
- Equipment monopolization without an approved policy.
- Hosting credit limits and service availability.
- Independent clean-clone validation.
- Exact deployed source revision and persistence evidence.
- Identification of earlier compiler warnings.

## Review conclusion

The candidate demonstrates substantial improvements in
authentication, authorization, concurrency, transactional
integrity, auditability and automated verification.

The successful regression suite does not establish that
every SRS requirement has been fully accepted.

Outstanding verification is tracked in RTM.md and must
remain visible until supported by observed evidence.