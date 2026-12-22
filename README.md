# Local backend setup

The API uses PostgreSQL at `localhost:5432` by default. The checked-in connection string intentionally has no database password. Store your local PostgreSQL password in .NET User Secrets from the repository root:

```powershell
dotnet user-secrets set 'ConnectionStrings:Default' 'Host=localhost;Port=5432;Database=eotc_icamis;Username=postgres;Password=YOUR_LOCAL_POSTGRES_PASSWORD' --project backend\src\EotcIcamis.WebApi
dotnet run --project backend\src\EotcIcamis.WebApi
```

Replace the placeholder with the password configured for your local PostgreSQL `postgres` role. This is separate from the demo application's `admin` login password. Do not put database credentials in tracked settings files.

## Governance & Administration

The Governance workspace includes council listings (from Organization committees), policy approval, meeting and decision tracking, compliance records, correspondence, and governance record metadata. Governance record documents remain in the configured document store; the module stores a reference rather than uploading file contents.

The Governance schema migration is generated but is not applied automatically. After confirming the local database connection, apply it with:

```powershell
dotnet ef database update --configuration GovernanceMigrations --context GovernanceDbContext --project backend\src\EotcIcamis.Infrastructure\EotcIcamis.Infrastructure.csproj --startup-project backend\src\EotcIcamis.WebApi\EotcIcamis.WebApi.csproj
```

Manual API examples are in [Governance.http](backend/src/EotcIcamis.WebApi/Governance.http).