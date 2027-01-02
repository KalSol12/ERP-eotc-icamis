#!/usr/bin/env bash
set -euo pipefail

INFRA_PROJECT="/src/backend/src/EotcIcamis.Infrastructure/EotcIcamis.Infrastructure.csproj"
STARTUP_PROJECT="/src/backend/src/EotcIcamis.WebApi/EotcIcamis.WebApi.csproj"

CONTEXTS=(
  "PlatformDbContext"
  "AuditDbContext"
  "IdentityDbContext"
  "OrganizationDbContext"
  "WorkflowDbContext"
  "GovernanceDbContext"
  "ParishRegistryDbContext"
  "WorkforceDbContext"
  "FinanceDbContext"
)

for ctx in "${CONTEXTS[@]}"; do
  echo "==> Applying migrations for ${ctx}..."
  dotnet ef database update \
    --configuration Release \
    --no-build \
    --context "${ctx}" \
    --project "${INFRA_PROJECT}" \
    --startup-project "${STARTUP_PROJECT}"
done

echo "==> All EF Core migrations applied successfully."
