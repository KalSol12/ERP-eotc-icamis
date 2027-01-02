# Separate Parish Registration from System Users

## Summary

Today the Parish Registry does not own the people it registers. When a parish member is
registered on the parish page (inline "new person") or via a register import, the registry
creates a row in **Identity** `identity.people` — the same table the **People** page and **User
Management** ("Link person record") read. That is why a parish member shows up on the People page
and why the User Management link dropdown shows parish members.

This plan **fully separates the entities**: the Parish Registry gets its own `ParishPerson`
(`parish_registry.people`) that it creates and owns; the registry stops creating Identity `Person`
rows. `identity.people` becomes system/staff people only (People page + User Management link). A
one-time migration copies registry-referenced people into the registry table (preserving their
`Id`) and removes the registry-only people from `identity.people`.

User decisions taken in clarification:
- **Fully separate entities** (own registry member entity; stop writing Identity `Person`).
- **User Management "Link person record" lists only system/staff people** (i.e. `identity.people`
  after the purge; no UI filtering hack needed).

---

## Current State Analysis

**Where the coupling lives** (all confirmed by reading the files):

1. Domain is already clean — [ParishRegistryDomain.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/Features/EotcIcamis.ParishRegistry/Domain/ParishRegistryDomain.cs)
   uses only `Guid` for `PersonId`/`ConfessorPersonId`/`MotherPersonId`/`HeadOfHouseholdPersonId`
   and does **not** reference Identity. So `ModuleBoundaryTests` passes today.

2. The coupling is in **WebApi + Infrastructure**:
   - [ParishRegistryImports.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.WebApi/Endpoints/ParishRegistryImports.cs#L805-L854)
     `FindOrCreatePersonAsync(IdentityDbContext …)` creates `new Person { … }` and
     `identityDb.People.Add(person)`. Called by **5 import pipelines** (`ImportMembersAsync` line
     282, `ImportInfantBaptismsAsync`, `ImportConvertBaptismsAsync`, `ImportMarriagesAsync`,
     `ImportDeathsAsync`) — each injects `IdentityDbContext identityDb` and calls
     `await identityDb.SaveChangesAsync` (lines 326, 437, 551, 671, 798).
   - [ParishRegistryEndpoints.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.WebApi/Endpoints/ParishRegistryEndpoints.cs)
     injects `IPersonDirectory people` and `IdentityDbContext identityDb`. `POST /memberships`
     (line 261) and `POST/PUT /sacraments` (lines 442, ~656) call `FindOrCreatePersonAsync`; ~12
     sites call `people.PersonExistsAsync(...)` (lines 108, 152, 195, 197, 230, 288, 470, 486–487,
     542, 651, 667–668, 713).
   - [ParishRegistryXlsxImport.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.WebApi/Endpoints/ParishRegistryXlsxImport.cs#L84)
     injects `IdentityDbContext identityDb` and forwards it to all 5 import methods.
   - [IPersonDirectory.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.Core/Abstractions/IPersonDirectory.cs)
     `PersonDirectory` reads `identity.people`; registered in
     [DependencyInjection.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.Infrastructure/DependencyInjection.cs#L31).

3. Frontend registry reads system people:
   [ParishRegistryWorkspace.tsx](file:///c:/Users/tenki/source/repos/eotc-icamis/frontend/src/components/ParishRegistryWorkspace.tsx#L274)
   loads `getPeople(accessToken)` → `/identity/people` into the `people` picker state, resolved by
   `personName()` (line 353).
   [UserManagementWorkspace.tsx](file:///c:/Users/tenki/source/repos/eotc-icamis/frontend/src/components/UserManagementWorkspace.tsx#L22-L53)
   loads the same `/identity/people` into the "Link person record" dropdown.

4. Other modules legitimately reference Identity `Person` (these stay): Organization
   (`committee_memberships`, `position_assignments`), Workforce (`employees`), Governance
   (`board_meetings`, `meeting_decisions`, `compliance_records`, `correspondence`). So
   `IPersonDirectory` and `identity.people` remain for system/staff.

**Registry person-reference columns to re-point** (all now in `parish_registry`):
`memberships.PersonId`, `member_profiles.PersonId`/`ConfessorPersonId`,
`household_members.PersonId`, `households.HeadOfHouseholdPersonId`,
`sacrament_register_entries.PersonId`/`RelatedPersonId`/`ConfessorPersonId`,
`baptism_register_details.MotherPersonId`.

**Schema/table facts** (confirmed): schemas are `identity`, `organization`, `workforce`,
`governance`, `parish_registry`. Migrations are hand-applied and live under
`Infrastructure/Persistence/Migrations/<Context>/`; `ParishRegistryDbContext.Schema == "parish_registry"`,
configs namespace `…Configurations.ParishRegistry`.

---

## Proposed Changes

### 1. New registry-owned person entity

File: [ParishRegistryDomain.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/Features/EotcIcamis.ParishRegistry/Domain/ParishRegistryDomain.cs)

Add a `ParishPerson : TenantEntity` that mirrors the fields the registry currently relies on from
Identity `Person`:

```csharp
/// <summary>
/// A person registered by the parish (member, household contact, sacrament subject, mother,
/// confessor). Owned by the Parish Registry and independent of Identity's system/staff Person.
/// </summary>
public sealed class ParishPerson : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? FatherName { get; set; }
    public string? GrandfatherName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? FullNameAm { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public bool IsActive { get; set; } = true;
}
```

Update the stale doc-comments on `Household`, `ParishMemberProfile`, `ParishMembership`,
`HouseholdMember` (lines 62, 76–79, 98, 118) to say the ids reference the registry's own
`ParishPerson` (no Identity mention).

### 2. EF configuration + DbContext

File: [ParishRegistryConfigurations.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.Infrastructure/Persistence/Configurations/ParishRegistry/ParishRegistryConfigurations.cs)

Add `ParishPersonConfiguration`: `ToTable("people", ParishRegistryDbContext.Schema)`,
`HasKey(Id)`, `Code` `HasMaxLength(50)` with unique index `{ChurchId, Code}`,
`FirstName/FatherName/GrandfatherName` `HasMaxLength(200)`, `FullName/FullNameAm`
`HasMaxLength(400)`, `Phone/Email` `HasMaxLength(256)`, `Gender` `HasMaxLength(20)`,
`HasAlternateKey({ChurchId, Id})` (matches `Person`'s tenant-consistency pattern).

File: [ParishRegistryDbContext.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.Infrastructure/Persistence/ParishRegistryDbContext.cs)

Add `public DbSet<ParishPerson> People => Set<ParishPerson>();` (line ~17).

> Decision: keep `PersonId`/`ConfessorPersonId`/etc. as **logical `Guid` references without a DB
> foreign key**, exactly as the registry does today. This keeps the change minimal and avoids
> FK-ordering problems with existing rows.

### 3. Stop creating/validating Identity Person in the registry (WebApi)

File: [ParishRegistryImports.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.WebApi/Endpoints/ParishRegistryImports.cs)

- Rename `FindOrCreatePersonAsync` → `FindOrCreateParishPersonAsync`, change the first parameter
  from `IdentityDbContext identityDb` to `ParishRegistryDbContext registryDb`, return
  `(ParishPerson? Person, string? Error)`, and build a `new ParishPerson { … }` instead of
  `new Person { … }` (body currently lines 805–854; de-dup query becomes `registryDb.People`).
- Remove the `IdentityDbContext identityDb` parameter from the 5 `Import*Async` methods and from
  the 5 `MapPost("/imports/…")` handler lambdas (lines 111, 126, 141, 156, 171).
- Remove each `await identityDb.SaveChangesAsync(ct);` (lines 326, 437, 551, 671, 798).
- Remove `using EotcIcamis.Identity.Domain;` (line 4).

Files: [ParishRegistryEndpoints.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.WebApi/Endpoints/ParishRegistryEndpoints.cs)

- Remove `using EotcIcamis.Identity.Domain;` and the injected `IPersonDirectory people` /
  `IdentityDbContext identityDb` parameters wherever they only serve registry person work
  (`POST /memberships` line 261, `POST /sacraments` line 442, `PUT /sacraments` ~656).
- Replace every `await people.PersonExistsAsync(id, ct)` with a local registry check, e.g. a
  private helper `Task<bool> PersonExistsAsync(ParishRegistryDbContext db, Guid id, CancellationToken ct) => db.People.AnyAsync(p => p.Id == id, ct);`
  and call it against `db`.
- Update the two inline `FindOrCreatePersonAsync(identityDb, …)` call sites (lines 293, 475) to the
  renamed registry method; update the `ChangeTracker.HasChanges()` save (line 345) — since the
  person is now in the same `registryDb`, they are saved by the existing `registryDb.SaveChangesAsync`.
- Keep the `NewPersonInput` contract and all request/response shapes unchanged (person ids are
  still `Guid`), so the HTTP API is source-compatible.

File: [ParishRegistryXlsxImport.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.WebApi/Endpoints/ParishRegistryXlsxImport.cs#L84)

- Remove the `IdentityDbContext identityDb` injection and stop passing it to the 5 import calls
  (lines 155–169).

### 4. Expose the registry's own people list

File: [ParishRegistryEndpoints.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.WebApi/Endpoints/ParishRegistryEndpoints.cs)

Add a read endpoint inside `MapParishRegistryEndpoints`:

```csharp
group.MapGet("/people", async (ParishRegistryDbContext db, CancellationToken ct) =>
{
    var people = await db.People.OrderBy(x => x.FullName).ToListAsync(ct);
    return Results.Ok(people.Select(p => new { p.Id, p.Code, p.FullName, p.IsActive }));
})
.RequirePermission(WellKnownPages.ParishMemberships, PermissionAction.View)
.WithSummary("List people registered by the Parish Registry.");
```

This is schema/source-compatible with what `getPeople` returned (id/fullName[/code, isActive]) so
the registry UI keeps working with a one-line source change.

### 5. Frontend

File: [ParishRegistryWorkspace.tsx](file:///c:/Users/tenki/source/repos/eotc-icamis/frontend/src/components/ParishRegistryWorkspace.tsx#L274)

- Change the person source from identity to the registry:
  `void getParishData<Row[]>('people', accessToken).then((data) => { if (active) setPeople(data); }).catch(() => {});`
- Remove the now-unused `getPeople` import if no other symbol needs it (check line 7 import list).

File: [UserManagementWorkspace.tsx](file:///c:/Users/tenki/source/repos/eotc-icamis/frontend/src/components/UserManagementWorkspace.tsx#L22-L53)

- **No change.** After the migration + registry change, `/identity/people` contains only
  system/staff people, so the "Link person record" dropdown already lists system/staff only.

No change to [api.ts](file:///c:/Users/tenki/source/repos/eotc-icamis/frontend/src/api.ts#L182) —
`getPeople` stays (still used by `OrganizationTerms.tsx` and `WorkforceWorkspace.tsx`, which
correctly reference system/staff people).

### 6. Data migration (copy + purge)

Generate a new ParishRegistry migration (e.g. `SeparateParishPeople`) with
`dotnet ef migrations add SeparateParishPeople --context ParishRegistryDbContext …` (Infrastructure
migration assembly, as configured), then hand-insert the data SQL into `Up`.

`Up` sequence:
1. `CreateTable` for `parish_registry.people` (from change 2, auto-generated).
2. Copy every person referenced by the registry, **preserving `Id`** so all existing
   `PersonId` values stay valid (no update of registry columns needed):

```sql
INSERT INTO parish_registry."people"
    ("Id","ChurchId","Code","FirstName","FatherName","GrandfatherName","FullName",
     "FullNameAm","Phone","Email","DateOfBirth","Gender","IsActive",
     "CreatedAtUtc","CreatedByUserId","ModifiedAtUtc","ModifiedByUserId")
SELECT p."Id", p."ChurchId", p."Code", p."FirstName", p."FatherName", p."GrandfatherName",
       p."FullName", p."FullNameAm", p."Phone", p."Email", p."DateOfBirth", p."Gender",
       p."IsActive", p."CreatedAtUtc", p."CreatedByUserId", p."ModifiedAtUtc", p."ModifiedByUserId"
FROM identity."people" p
WHERE p."Id" IN (
    SELECT m."PersonId" FROM parish_registry."memberships" m
    UNION SELECT hm."PersonId" FROM parish_registry."household_members" hm
    UNION SELECT mp."PersonId" FROM parish_registry."member_profiles" mp
    UNION SELECT mp."ConfessorPersonId" FROM parish_registry."member_profiles" mp WHERE mp."ConfessorPersonId" IS NOT NULL
    UNION SELECT s."PersonId" FROM parish_registry."sacrament_register_entries" s
    UNION SELECT s."RelatedPersonId" FROM parish_registry."sacrament_register_entries" s WHERE s."RelatedPersonId" IS NOT NULL
    UNION SELECT s."ConfessorPersonId" FROM parish_registry."sacrament_register_entries" s WHERE s."ConfessorPersonId" IS NOT NULL
    UNION SELECT b."MotherPersonId" FROM parish_registry."baptism_register_details" b WHERE b."MotherPersonId" IS NOT NULL
    UNION SELECT h."HeadOfHouseholdPersonId" FROM parish_registry."households" h WHERE h."HeadOfHouseholdPersonId" IS NOT NULL
);
```

3. Remove the registry-only people from `identity.people` (so they stop appearing on the People
   page and in the User Management link dropdown), keeping anyone still referenced by another
   module (system/staff):

```sql
DELETE FROM identity."people" p
WHERE p."Id" IN ( /* same registry-referenced id union as above */ )
  AND NOT EXISTS (SELECT 1 FROM identity."user_church_memberships" u WHERE u."PersonId" = p."Id")
  AND NOT EXISTS (SELECT 1 FROM organization."committee_memberships" c WHERE c."PersonId" = p."Id")
  AND NOT EXISTS (SELECT 1 FROM organization."position_assignments" a WHERE a."PersonId" = p."Id")
  AND NOT EXISTS (SELECT 1 FROM workforce."employees" e WHERE e."PersonId" = p."Id")
  AND NOT EXISTS (SELECT 1 FROM governance."board_meetings" b WHERE b."CalledByPersonId" = p."Id")
  AND NOT EXISTS (SELECT 1 FROM governance."meeting_decisions" d
                  WHERE d."ProposedByPersonId" = p."Id" OR d."SecondedByPersonId" = p."Id"
                     OR d."ActionAssignedToPersonId" = p."Id")
  AND NOT EXISTS (SELECT 1 FROM governance."compliance_records" r
                  WHERE r."ResponsiblePersonId" = p."Id" OR r."VerifiedByPersonId" = p."Id")
  AND NOT EXISTS (SELECT 1 FROM governance."correspondence" x WHERE x."AssignedToPersonId" = p."Id");
```

`Down`: best-effort — re-insert `identity.people` rows from `parish_registry.people` where the id is
absent, then drop `parish_registry.people`.

> Decision: the seed/demo admin person (`P-0001`, linked by
> [PlatformSeeder.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.Infrastructure/Seeding/PlatformSeeder.cs)) is
> referenced by `user_church_memberships`, so the purge keeps it.

### 7. Tests

File: [ParishRegistryPostgresTests.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/tests/EotcIcamis.UnitTests/ParishRegistry/ParishRegistryPostgresTests.cs)

- `PersonReferenceAndMembershipHistoryRoundTrip` (line 71): replace the Identity `Person` +
  `PersonDirectory` usage with a `ParishPerson` added to `f.Registry.People`; assert the registry
  round-trips it and `Assert.False(await f.Registry.People.AnyAsync(p => p.Id == Guid.NewGuid()))`;
  drop the `directory.…` assertions.
- Remove the now-unused `IdentityDbContext Identity` from the `Fixture` (line 36/53/64) and the
  `using EotcIcamis.Identity.Domain;` (line 2) and `using EotcIcamis.Infrastructure.Services;`
  (if `PersonDirectory` was the only use).
- Add one assertion (in the same test or a small new one) proving separation: registering a parish
  person adds a row to `parish_registry.people` and does **not** add to `identity.people`.
- The other tests (`DuplicateActiveRegistrationIsRejected`, `HouseholdAndUnitTermsPreserveHistory`,
  `SacramentCorrectionRetainsOriginalEntry`, `ConcurrentDuplicateBusinessRowsAreRejectedByPostgres`)
  use bare `Guid` person ids and need no change.

File: [ModuleBoundaryTests.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/tests/EotcIcamis.ArchitectureTests/ModuleBoundaryTests.cs)

- No change expected (domain still Identity-free). Verify it still passes.

### 8. Explicit non-goals

- [DataMigrationService.cs](file:///c:/Users/tenki/source/repos/eotc-icamis/backend/src/EotcIcamis.Infrastructure/DataMigration/DataMigrationService.cs)
  (`MigrateIdentityAsync` → Identity `Person`) is a one-time legacy importer, not the live parish
  registration flow, and is left unchanged.
- Organization / Workforce / Governance keep referencing Identity `Person` (they describe
  system/staff). `IPersonDirectory` and `PersonDirectory` remain.
- No HTTP contract changes (ids stay `Guid`; `NewPersonInput`/responses unchanged).

---

## Assumptions & Decisions

- Registry `ParishPerson` mirrors Identity `Person` fields; no parish-only profile fields are moved
  onto it (those stay on `ParishMemberProfile`, unchanged).
- References remain logical (`Guid`, no cross-table FK) to keep the change minimal.
- The migration preserves `Id` values, so no registry reference columns are rewritten.
- Only registry-referenced people are purged from `identity.people`, and only when no other module
  references them.
- The registry people-list endpoint is gated by `registry.memberships:View` (all registry roles
  have it) since one picker feeds memberships, sacraments and households.

---

## Verification

1. Backend build: `dotnet build backend/EotcIcamis.slnx -v q --nologo` → 0 warnings / 0 errors.
2. Frontend types: `npx tsc --noEmit` (in `frontend/`) → exit 0.
3. Migration created and reviewed: `dotnet ef migrations add SeparateParishPeople --context ParishRegistryDbContext --configuration ParishRegistryMigrations --project backend/src/EotcIcamis.Infrastructure --startup-project backend/src/EotcIcamis.WebApi` (adjust flags to match README); confirm the SQL in `Up`.
4. Apply: `dotnet ef database update --context ParishRegistryDbContext …` (per README). Then confirm
   with SQL that `parish_registry.people` holds the previously registry-referenced persons and that
   those persons are gone from `identity.people` unless still referenced elsewhere.
5. Runtime check: restart the API, re-login, register a parish member on the parish page → the
   member appears in the parish pickers and **not** on the People page; User Management "Link person
   record" lists only system/staff people.
6. Architecture tests: `dotnet test backend/EotcIcamis.ArchitectureTests` (module boundary intact).
7. (If a disposable PG DB is provided) `EOTC_PARISH_TEST_CONNECTION=… dotnet test backend/tests/EotcIcamis.UnitTests --filter ParishRegistry`.
