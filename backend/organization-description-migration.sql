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

