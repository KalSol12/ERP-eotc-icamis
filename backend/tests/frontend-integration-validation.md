# Frontend integration validation

## Scope

Business API smoke checks ran against a new disposable PostgreSQL cluster and a local API. The cluster was stopped and removed after testing. No migrations were applied to the normal database.

The browser could load the existing login page, whose console showed no warnings or errors at that time. It could not reach the isolated frontend address. Authenticated screen interaction, network inspection, sidebar visibility, responsive layouts, and browser error states remain unverified.

## API results

The final run recorded 32 successful checks and three HTTP 403 responses. These are API checks, not browser workflow passes.

| Module | Observed results | Remaining work |
| --- | --- | --- |
| Organization | Type, position and committee creation and updates passed. Unit creation and list requests passed. | Browser hierarchy navigation and visual error states. |
| People | Create and list passed. Duplicate code now returns 409 after a fix; previously it returned 500. | Person editing has no corresponding frontend workflow or existing update endpoint. |
| Platform | Fiscal creation and listing passed. Duplicate period returned 409. Number sequence configuration returned 204 and listing passed. | Browser state transitions and number reservation. |
| Workflow | Definition creation, listing and stage listing passed. | Stage editing and runtime operations are absent from the frontend workspace. |
| Governance | Policy creation, update and list passed. Meeting, compliance, correspondence and record lists passed. | Other write workflows and decisions were not exercised. |
| Parish Registry | Membership, household and sacrament list requests returned 403. | Registration and listing through the browser remain blocked or unverified. Specialist access review remains outstanding. |

## Changes and builds

Person creation now validates field lengths and returns a conflict for duplicate codes, including concurrent unique-key conflicts. The People workspace now displays loading and empty states.

The Release backend build and the frontend TypeScript/Vite production build passed.

The smoke script is `backend/tests/frontend-business-smoke.ps1`. It creates records and requires a seeded disposable API, `EOTC_DISPOSABLE_TEST=yes`, and `EOTC_TEST_PASSWORD`. It must never be pointed at the normal database.

## Outstanding validation

Complete authenticated browser testing, including failed requests, loading and success states, duplicate clicks, sidebar navigation and mobile layouts. Specialist review is still required for access-control behavior, tenant isolation and audit security. No access policies were changed.
