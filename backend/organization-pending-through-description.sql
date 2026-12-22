START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.committee_memberships DROP CONSTRAINT "FK_committee_memberships_committees_CommitteeId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.committees DROP CONSTRAINT "FK_committees_organization_units_OrganizationUnitId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_type_modules DROP CONSTRAINT "FK_organization_type_modules_organization_types_OrganizationTy~";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_units DROP CONSTRAINT "FK_organization_units_organization_types_OrganizationTypeId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_units DROP CONSTRAINT "FK_organization_units_organization_units_ParentId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.position_assignments DROP CONSTRAINT "FK_position_assignments_organization_units_OrganizationUnitId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.position_assignments DROP CONSTRAINT "FK_position_assignments_positions_PositionId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    DROP INDEX organization."IX_position_assignments_OrganizationUnitId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    DROP INDEX organization."IX_position_assignments_PositionId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    DROP INDEX organization."IX_organization_units_OrganizationTypeId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    DROP INDEX organization."IX_organization_units_ParentId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    DROP INDEX organization."IX_organization_type_modules_OrganizationTypeId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    DROP INDEX organization."IX_committees_OrganizationUnitId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    DROP INDEX organization."IX_committee_memberships_CommitteeId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.positions ADD CONSTRAINT "AK_positions_ChurchId_Id" UNIQUE ("ChurchId", "Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_units ADD CONSTRAINT "AK_organization_units_ChurchId_Id" UNIQUE ("ChurchId", "Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_types ADD CONSTRAINT "AK_organization_types_ChurchId_Id" UNIQUE ("ChurchId", "Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.committees ADD CONSTRAINT "AK_committees_ChurchId_Id" UNIQUE ("ChurchId", "Id");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    CREATE INDEX "IX_positions_ChurchId_OrganizationTypeId" ON organization.positions ("ChurchId", "OrganizationTypeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    CREATE INDEX "IX_position_assignments_ChurchId_PositionId" ON organization.position_assignments ("ChurchId", "PositionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    CREATE INDEX "IX_organization_units_ChurchId_OrganizationTypeId" ON organization.organization_units ("ChurchId", "OrganizationTypeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    CREATE INDEX "IX_organization_units_ChurchId_ParentId" ON organization.organization_units ("ChurchId", "ParentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    CREATE INDEX "IX_committees_ChurchId_OrganizationUnitId" ON organization.committees ("ChurchId", "OrganizationUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.church_module_enablements ADD CONSTRAINT "FK_church_module_enablements_churches_ChurchId" FOREIGN KEY ("ChurchId") REFERENCES organization.churches ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.committee_memberships ADD CONSTRAINT "FK_committee_memberships_churches_ChurchId" FOREIGN KEY ("ChurchId") REFERENCES organization.churches ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.committee_memberships ADD CONSTRAINT "FK_committee_memberships_committees_ChurchId_CommitteeId" FOREIGN KEY ("ChurchId", "CommitteeId") REFERENCES organization.committees ("ChurchId", "Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.committees ADD CONSTRAINT "FK_committees_churches_ChurchId" FOREIGN KEY ("ChurchId") REFERENCES organization.churches ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.committees ADD CONSTRAINT "FK_committees_organization_units_ChurchId_OrganizationUnitId" FOREIGN KEY ("ChurchId", "OrganizationUnitId") REFERENCES organization.organization_units ("ChurchId", "Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_type_modules ADD CONSTRAINT "FK_organization_type_modules_churches_ChurchId" FOREIGN KEY ("ChurchId") REFERENCES organization.churches ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_type_modules ADD CONSTRAINT "FK_organization_type_modules_organization_types_ChurchId_Organ~" FOREIGN KEY ("ChurchId", "OrganizationTypeId") REFERENCES organization.organization_types ("ChurchId", "Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_types ADD CONSTRAINT "FK_organization_types_churches_ChurchId" FOREIGN KEY ("ChurchId") REFERENCES organization.churches ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_units ADD CONSTRAINT "FK_organization_units_churches_ChurchId" FOREIGN KEY ("ChurchId") REFERENCES organization.churches ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_units ADD CONSTRAINT "FK_organization_units_organization_types_ChurchId_Organization~" FOREIGN KEY ("ChurchId", "OrganizationTypeId") REFERENCES organization.organization_types ("ChurchId", "Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.organization_units ADD CONSTRAINT "FK_organization_units_organization_units_ChurchId_ParentId" FOREIGN KEY ("ChurchId", "ParentId") REFERENCES organization.organization_units ("ChurchId", "Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.position_assignments ADD CONSTRAINT "FK_position_assignments_churches_ChurchId" FOREIGN KEY ("ChurchId") REFERENCES organization.churches ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.position_assignments ADD CONSTRAINT "FK_position_assignments_organization_units_ChurchId_Organizati~" FOREIGN KEY ("ChurchId", "OrganizationUnitId") REFERENCES organization.organization_units ("ChurchId", "Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.position_assignments ADD CONSTRAINT "FK_position_assignments_positions_ChurchId_PositionId" FOREIGN KEY ("ChurchId", "PositionId") REFERENCES organization.positions ("ChurchId", "Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.positions ADD CONSTRAINT "FK_positions_churches_ChurchId" FOREIGN KEY ("ChurchId") REFERENCES organization.churches ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    ALTER TABLE organization.positions ADD CONSTRAINT "FK_positions_organization_types_ChurchId_OrganizationTypeId" FOREIGN KEY ("ChurchId", "OrganizationTypeId") REFERENCES organization.organization_types ("ChurchId", "Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261221063629_AddOrganizationTenantIntegrity') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261221063629_AddOrganizationTenantIntegrity', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261222011234_AddOrganizationUnitDescription') THEN
    ALTER TABLE organization.organization_units ADD "Description" character varying(1000);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261222011234_AddOrganizationUnitDescription') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261222011234_AddOrganizationUnitDescription', '10.0.16');
    END IF;
END $EF$;
COMMIT;

