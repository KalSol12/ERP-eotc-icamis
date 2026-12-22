# Parish Registry functional validation

Status **PARTIALLY VALIDATED**.

## Latest disposable API run

The disposable migration chain completed. The API workflow reached the first household creation request and received HTTP 403 instead of the expected HTTP 400 for an invalid name. The run stopped there.

No registry writes or concurrent requests were verified in this run. The test instance and its database were removed. The normal database was not migrated.

## Defect and handover

| Observation | Status | Owner |
| --- | --- | --- |
| First household write returned 403 | Open, cause undetermined | Qualified specialist |
| Remaining workflow and persistence checks | Blocked by the first write | Functional testing after specialist review |
| Concurrent registration, status, household, unit and sacrament checks | Not reached | Functional testing after specialist review |

The [workflow script](parish-registry-workflows.ps1) includes sequential and concurrent business checks. Its later checks have not yet been validated in a successful API run.

## Earlier results

Five PostgreSQL integration tests passed. Coverage includes person and organization references, registration history, household records, organization terms and preservation of original sacrament entries.

One test also ran eight simultaneous database inserts for each of active registrations, household members and open unit terms. PostgreSQL accepted one insert per group and rejected the duplicates. These direct database tests do not establish API concurrency or transaction behavior.

## Specialist handover

HTTP 403 diagnosis, authorization changes, access-control regression, tenant isolation and audit security verification remain with the qualified specialist. No access settings were changed for this run.
