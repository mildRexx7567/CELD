# CELD — AI Usage and Critical Evaluation

## Project information

- Project: Campus Equipment Lending Desk (CELD)
- SRS: v1.1.1
- Candidate revision: 299baf7
- Branch: srs-final-compliance
- AI tool: OpenAI ChatGPT

## 1. Purpose of AI assistance

ChatGPT was used as a development assistant during
implementation, debugging, testing and documentation.

AI assistance included:

- Architecture analysis.
- C# and ASP.NET Core implementation.
- React and TypeScript implementation.
- Entity Framework Core migrations.
- PostgreSQL configuration.
- Authentication and authorization improvements.
- Integration test generation.
- Git and GitHub Actions guidance.
- Deployment troubleshooting.
- Requirements traceability and documentation.

AI-generated recommendations were not treated as
authoritative requirements or proof of correctness.

## 2. Human responsibilities

The developer performed the following activities:

- Executed development commands.
- Configured development and hosting environments.
- Reviewed and applied proposed source changes.
- Ran builds and automated tests.
- Tested application workflows in the browser.
- Managed Git commits and branches.
- Investigated reported failures.
- Configured deployment services.
- Reported observed results for further analysis.

AI assistance did not replace execution evidence,
instructor approval or final acceptance testing.

## 3. Critical evaluation records

### AI-001 — Client-side authentication

AI contribution:
Suggested replacing client-side role storage with
server-validated authentication and authorization.

Evaluation:
Browser navigation alone was insufficient to protect
server resources.

Decision:
Accepted the server-side security approach.

Verification:
Authentication, authorization and ownership tests passed.

Related revisions:
bbe220d, 17ae8cf.

### AI-002 — Database provider and hosting

AI contribution:
Assisted with SQL Server hosting and deployment alternatives.

Observed problem:
The intended Azure route was blocked, and the Railway
SQL Server configuration exceeded available resources.

Decision:
Rejected the unsuccessful hosting configuration.
Selected PostgreSQL with Neon persistence and Railway API
hosting, subject to instructor approval.

Verification:
An earlier deployed release successfully connected to
PostgreSQL and retained records across a restart.

Limitation:
Final candidate deployment remains pending.

### AI-003 — Reservation concurrency

AI contribution:
Suggested a PostgreSQL date-overlap exclusion constraint
to prevent conflicting reservations.

Critical evaluation:
The SRS required one active reservation per equipment item,
regardless of requested dates.

The original solution was therefore insufficient to
represent the final requirement.

Decision:
Replace date-based exclusivity with a unique partial index
covering Reserved and CheckedOut states.

Verification:
Concurrent requests with equal and different dates
produced one successful reservation and one conflict.

### AI-004 — Database deadlock

AI contribution:
Initially retained the original exclusion constraint
alongside the new unique partial index.

Observed problem:
GitHub Actions exposed a PostgreSQL deadlock.

Decision:
Reject the redundant constraint.
Remove it and improve concurrent test cleanup.

Verification:
Both concurrency regression tests passed after the
correction and development migration.

Revision:
07ac9ef.

This demonstrates that AI-generated code can compile
successfully while still containing concurrency defects.

### AI-005 — Unapproved reservation quotas

AI contribution:
Suggested limits on active reservations and open loans
to reduce equipment monopolization.

Critical evaluation:
These restrictions were not authorized by the SRS.

Decision:
Remove the quotas rather than silently introduce
additional business rules.

Verification:
A Student successfully reserved four distinct items,
and Staff recorded three pickups.

Revision:
6b65e81.

Remaining risk:
Equipment monopolization requires an approved policy.

### AI-006 — Authentication mechanism correction

AI contribution:
Initially assisted with server-side bearer-token sessions.

Critical evaluation:
The SRS explicitly required cookie-based authentication.

Decision:
Replace browser-accessible bearer tokens with HttpOnly
cookies and add CSRF protection.

Verification:
Ten dedicated cookie-security tests passed.
Manual login, refresh and logout checks passed.

Revision:
e1eb5be.

Remaining verification:
Production HTTPS cookie attributes and proxy behavior.

### AI-007 — Performance acceptance criteria

AI contribution:
Initially proposed a general concurrent-request
performance test with a five-second threshold.

Critical evaluation:
The SRS specified a two-second response-time bound
with at least 50 items and 100 historical reservations.

Decision:
Retain the general diagnostic test and add a dedicated
SRS performance benchmark.

Verification:
The benchmark was implemented and an earlier CI run passed.

Remaining verification:
Retain final measured results and confirm instructor
approval of the test environment.

### AI-008 — Database environment safety

AI contribution:
Generated PowerShell commands for database migrations
and test execution.

Critical evaluation:
Migration commands must never accidentally target
the production database during development.

Decision:
Use explicit database-host and environment checks.
Request passwords through credential prompts.
Do not embed real credentials in committed files.

Observed result:
A development database verification check stopped
execution when the connection was not confirmed.

The connection was corrected before migrations resumed.

### AI-009 — Safe API exception handling

AI contribution:
Suggested centralized exception handling and
Cache-Control: no-store.

Critical evaluation:
A successful compilation alone could not demonstrate
that internal exception information was protected.

Decision:
Add dedicated integration tests, including a simulated
service exception through dependency injection.

Verification:
Five cache-security cases and one exception-security
case passed.

Revision:
299baf7.

### AI-010 — Documentation accuracy

AI contribution:
Assisted with README, RTM, ADR and hardening documentation.

Critical evaluation:
Generated documentation can contain outdated assumptions,
incorrect identifiers or unsupported completion claims.

Decision:
Compare documentation against the implemented source,
SRS, Git history and observed test results.

Keep incomplete requirements explicitly marked
PARTIAL or PENDING.

Remaining verification:
Final documentation cross-check and independent clean clone.

## 4. Verification summary

Candidate revision: 299baf7.

Observed local integration results:

- Total: 63
- Passed: 63
- Failed: 0
- Skipped: 0
- Duration: 63.4 seconds

The SRS performance benchmark runs separately in CI.

Final candidate CI was reported green.
Exact final CI artifact retention remains pending.

Automated test success is evidence of the tested
behaviors, not proof of complete system correctness.

## 5. Responsible AI usage

The project follows these development principles:

- Do not treat generated code as automatically correct.
- Validate proposed behavior against the SRS.
- Do not introduce unapproved business requirements.
- Compile and test changes before accepting them.
- Use real relational persistence for concurrency tests.
- Keep credentials outside committed source files.
- Record actual failures and corrective actions.
- Distinguish observed results from expected results.
- Disclose unresolved limitations.
- Preserve human responsibility for the final submission.

## 6. Lessons learned

AI assistance accelerated implementation and debugging,
but several recommendations required correction.

The most significant lessons were:

1. Client-side controls are not security boundaries.
2. Database constraints must represent actual business rules.
3. Redundant constraints can introduce concurrency defects.
4. A green build does not prove functional correctness.
5. Passing tests do not establish complete SRS compliance.
6. Business policies require approval, not AI assumptions.
7. Deployment must be verified independently of local success.
8. Documentation must match the actual source revision.

## 7. Evidence and related documents

- Git commit history.
- GitHub Actions execution history.
- Automated integration tests.
- Developer-reported manual verification results.
- README.md.
- docs/RTM.md.
- docs/ADR.md.
- docs/HARDENING.md.

This document is a retrospective summary of AI-assisted
development, not a verbatim transcript of every prompt.

The developer must review this record for accuracy
before final submission.