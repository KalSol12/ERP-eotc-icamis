# Frontend validation follow-up

Status remains partially validated. No merge or deployment was performed.

## Change review handover

The previous assistant changed `RbacEndpoints.cs` to validate person fields and return 409 for duplicate person codes, including database uniqueness conflicts. This explains that change's purpose. A complete authorization diff review has not been performed. A qualified specialist should review the complete staged and unstaged changes and related authorization files before merge or deployment.

The temporary validation runner and business smoke script were removed or replaced with the guarded test scripts in `backend/tests`. The interrupted stage-test cluster was cleaned up, and the successful run used a separate disposable cluster.

## Parish Registry

The previous disposable API run returned 403 for these requests

- `GET /api/parish-registry/memberships`
- `GET /api/parish-registry/households`
- `GET /api/parish-registry/sacraments`

The smoke test retained status codes, not response bodies. No access policy was changed. Response-body collection and access diagnosis remain for the specialist.

## Browser observations

The existing authenticated session rendered People and Organization. At a 390 × 844 viewport, Organization navigation, unit type, position and committee screens opened. A position edit form opened and was cancelled without saving. The People form and list rendered. The browser console showed no warnings or errors in the sampled check.

The running Platform number-sequence screen returned a server error for a missing database column. After the frontend error-message change, the page displayed a short message. The normal database was not migrated or modified. The running session did not expose Workflow or Parish Registry navigation, so their browser workflows were not verified. No browser writes were made to the normal database.

## Implementation and tests

- Workflow stage names can be edited using the existing update endpoint. Other stage fields are carried forward, including conversion of the returned approval-mode name to the integer expected by the update DTO.
- A disposable API test passed stage creation, listing, name update and persistence. The reusable smoke test is `workflow-stage-smoke.ps1`. Browser editing of a stage remains unverified.
- People editing remains pending because the existing API has no person update endpoint. Workflow runtime screens and stage creation remain unimplemented in the frontend.
- Server errors and 403 responses now show concise messages. Structured business validation errors remain available to the UI.
- Release backend and frontend production builds passed.

Further authenticated testing on a disposable instance is needed for persistence, duplicate clicks, all loading and empty states, and additional viewport sizes. Specialist review remains required for the RBAC change and Parish Registry access.
