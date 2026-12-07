# CELD — Release Notes

## Release candidate

- Project: CELD
- SRS: v1.1.1
- Candidate code revision: 299baf7
- Branch: srs-final-compliance
- Status: Awaiting final deployment and acceptance
- Previous production revision: 4be8c56

The candidate is not yet the active production release.

## 1. Functional improvements

### Public equipment catalog

- Anonymous equipment browsing.
- Case-insensitive name search.
- Category filtering.
- Equipment descriptions and detail pages.
- Server-derived equipment availability.
- Loading, empty and missing-item feedback.

### Authentication and authorization

- Server-validated sessions.
- Password hashing.
- HttpOnly session cookies.
- Session expiration and revocation.
- CSRF protection.
- Role-based API authorization.
- Student reservation ownership enforcement.
- Two Student accounts and one Staff account supported.

### Reservation management

- Student-only reservation creation.
- Authenticated Student identity derived by the server.
- Owner-only reservation cancellation.
- One active reservation per equipment item.
- Available equipment selection.
- Reservation creation timestamps.
- Status filtering.
- Chronological reservation history.

### Staff lending operations

- Separate pickup and return queues.
- Equipment and Student information.
- Explicit reservation status transitions.
- Staff-only pickup and return operations.
- Reservation history inspection.
- Availability refresh after completed operations.

## 2. Security and reliability improvements

- Database-enforced reservation exclusivity.
- Atomic reservation and history persistence.
- Restricted foreign-key relationships.
- Concurrency conflict handling.
- Removal of redundant exclusion constraint.
- Controlled exception responses.
- Diagnostic trace identifiers.
- Cache-Control: no-store.
- Restricted CORS configuration.
- Login rate limiting.
- Updated vulnerable dependency references.
- Development database connection safeguards.

## 3. Verification results

Candidate code revision: 299baf7.

Local PostgreSQL integration regression:

| Metric | Observed result |
|---|---|
| Total tests | 63 |
| Passed | 63 |
| Failed | 0 |
| Skipped | 0 |
| Duration | 63.4 seconds |

The dedicated SRS performance benchmark runs separately
in isolated CI PostgreSQL.

Final candidate CI was reported successful.
Exact run URL, test count and TRX retention remain pending.

### Performance benchmark

The dedicated SRS benchmark uses:

- At least 50 equipment items.
- At least 100 historical reservations.
- Application warm-up.
- Catalog and reservation list requests.
- Maximum response-time target of two seconds.

Earlier CI execution succeeded.

Final measured results and instructor approval of the
test environment must be retained before acceptance.

### CI failure and recovery

Intentional failure revision: 159d3a3.
Recovery revision: f216386.

Actual concurrency defect revision: c892b01.
Recovery revision: 07ac9ef.

The pipeline demonstrated both intentional failure
detection and recovery from an actual database defect.

## 4. Deployment environments

### Frontend

Provider: Vercel

https://celd.vercel.app

### Backend

Provider: Railway

https://celd-production.up.railway.app

Health endpoint:

https://celd-production.up.railway.app/api/status

### Database

Provider: Neon PostgreSQL.

Production and development database environments
are maintained separately.

Database credentials are not included in this document.

Alternative hosting and database provider approval
must be confirmed with the instructor.

## 5. Pending production migrations

The candidate introduces five migrations after the
previous production release:

1. 20261205195621_AddEquipmentDescription
2. 20261205205143_OneActiveReservationPerEquipment
3. 20261205213334_AddReferentialIntegrity
4. 20261205214648_AddReservationCreatedAt
5. 20261205231302_RemoveRedundantReservationExclusion

These migrations were applied to the development database.

Production migration status must be checked independently
before applying any changes.

## 6. Release procedure

The following is a planned procedure, not evidence
of completed deployment.

1. Complete documentation review.
2. Commit and push the release candidate.
3. Confirm successful GitHub Actions execution.
4. Retain the final CI test artifact.
5. Validate the README using a clean clone.
6. Confirm production database identity.
7. Create and verify a current database recovery point.
8. Check existing records for migration incompatibilities.
9. Stop or isolate production writes during migration.
10. Apply the reviewed production migrations.
11. Provision the second Student account securely.
12. Deploy the approved source revision.
13. Verify backend health and database connectivity.
14. Verify frontend API routing and HTTPS cookies.
15. Execute final acceptance checks.
16. Record deployed source revisions and evidence.

No production database operation should proceed without
explicit environment verification.

## 7. Production acceptance checklist

- [ ] Frontend loads successfully.
- [ ] Backend health endpoint succeeds.
- [ ] Database connectivity succeeds.
- [ ] Anonymous catalog browsing succeeds.
- [ ] Student 1 login succeeds.
- [ ] Student 2 login succeeds.
- [ ] Staff login succeeds.
- [ ] HTTPS session cookie attributes are verified.
- [ ] Student reservation creation succeeds.
- [ ] Cross-student reservation access is refused.
- [ ] Duplicate active reservation is refused.
- [ ] Staff pickup succeeds.
- [ ] Staff return succeeds.
- [ ] Equipment becomes available after return.
- [ ] Owner cancellation succeeds.
- [ ] Reservation history contains actor and timestamp.
- [ ] Logout invalidates the session.
- [ ] Completed records survive application restart.
- [ ] Exact frontend and backend source revisions recorded.
- [ ] Final acceptance evidence retained.

Unchecked items represent pending candidate verification.

## 8. Recovery procedure

If a release fails:

1. Stop further deployment changes.
2. Preserve logs and failure evidence.
3. Prevent additional incompatible database writes.
4. Identify the failing application or database component.
5. Check compatibility with the previous application revision.
6. Restore a compatible application revision if safe.
7. If necessary, recover the database from a verified
   pre-release recovery point.
8. Verify database integrity and application connectivity.
9. Repeat critical authentication and lending checks.
10. Document the failure and corrective action.

Application rollback alone may not be sufficient after
database schema changes.

Database restoration can discard newer records.
Do not restore or overwrite production data without
reviewing the consequences.

## 9. Known limitations

- Final candidate production deployment remains pending.
- Instructor approval of alternative infrastructure
  and performance environment remains pending.
- Complete error-contract consistency requires review.
- Systematic keyboard accessibility verification is pending.
- Lost-response and stale-client scenarios require review.
- Production login rate-limiting behavior requires verification.
- Some legacy reservations lack creation timestamps.
- Legacy date fields and inventory-management functionality
  require final scope review.
- Reservation quotas and automated expiration policies
  are not included without approved requirement changes.
- Equipment monopolization remains a business risk.
- Hosting credits and free service availability are limited.
- Earlier compiler warnings require identification.

## 10. Release evidence

GitHub repository:

https://github.com/mildRexx7567/CELD

GitHub Actions:

https://github.com/mildRexx7567/CELD/actions

Previous production CI:

https://github.com/mildRexx7567/CELD/actions/runs/47537901713

Final release evidence:

| Evidence | Status |
|---|---|
| Candidate code revision | 299baf7 |
| Final release commit | Pending |
| Final CI run URL | Pending |
| Final TRX artifact | Pending |
| Final performance measurements | Pending |
| Clean-clone verification | Pending |
| Production database migrations | Pending |
| Frontend deployed revision | Pending |
| Backend deployed revision | Pending |
| Production acceptance results | Pending |
| Production persistence verification | Pending |

## 11. Related documentation

- README.md
- docs/RTM.md
- docs/ADR.md
- docs/HARDENING.md
- docs/AI-USAGE.md

## Release conclusion

The candidate includes substantial functional, security,
persistence and verification improvements.

It must not be described as fully deployed or fully
accepted until the outstanding release checks have
been executed and their results recorded.