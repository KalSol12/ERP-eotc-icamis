# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy build props and project files first for better layer caching.
COPY backend/Directory.Build.props backend/
COPY backend/src/EotcIcamis.Core/EotcIcamis.Core.csproj backend/src/EotcIcamis.Core/
COPY backend/src/EotcIcamis.Infrastructure/EotcIcamis.Infrastructure.csproj backend/src/EotcIcamis.Infrastructure/
COPY backend/src/EotcIcamis.WebApi/EotcIcamis.WebApi.csproj backend/src/EotcIcamis.WebApi/
COPY backend/src/Features/EotcIcamis.Audit/EotcIcamis.Audit.csproj backend/src/Features/EotcIcamis.Audit/
COPY backend/src/Features/EotcIcamis.Finance/EotcIcamis.Finance.csproj backend/src/Features/EotcIcamis.Finance/
COPY backend/src/Features/EotcIcamis.Governance/EotcIcamis.Governance.csproj backend/src/Features/EotcIcamis.Governance/
COPY backend/src/Features/EotcIcamis.Identity/EotcIcamis.Identity.csproj backend/src/Features/EotcIcamis.Identity/
COPY backend/src/Features/EotcIcamis.Organization/EotcIcamis.Organization.csproj backend/src/Features/EotcIcamis.Organization/
COPY backend/src/Features/EotcIcamis.ParishRegistry/EotcIcamis.ParishRegistry.csproj backend/src/Features/EotcIcamis.ParishRegistry/
COPY backend/src/Features/EotcIcamis.Platform/EotcIcamis.Platform.csproj backend/src/Features/EotcIcamis.Platform/
COPY backend/src/Features/EotcIcamis.Workflow/EotcIcamis.Workflow.csproj backend/src/Features/EotcIcamis.Workflow/
COPY backend/src/Features/EotcIcamis.Workforce/EotcIcamis.Workforce.csproj backend/src/Features/EotcIcamis.Workforce/

RUN dotnet restore backend/src/EotcIcamis.WebApi/EotcIcamis.WebApi.csproj

COPY backend/src backend/src
RUN dotnet build backend/src/EotcIcamis.WebApi/EotcIcamis.WebApi.csproj -c Release --no-restore

# One-shot EF Core migrator stage used by docker-compose before starting the API.
FROM build AS migrator
RUN dotnet tool install --global dotnet-ef --version 10.0.16
ENV PATH="${PATH}:/root/.dotnet/tools"
COPY deploy/migrate.sh /usr/local/bin/migrate.sh
RUN sed -i 's/\r$//' /usr/local/bin/migrate.sh && chmod +x /usr/local/bin/migrate.sh
ENTRYPOINT ["/usr/local/bin/migrate.sh"]

FROM build AS publish
RUN dotnet publish backend/src/EotcIcamis.WebApi/EotcIcamis.WebApi.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Debian aspnet image includes ICU (required since InvariantGlobalization=false).
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=publish /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production \
    PORT=8080

EXPOSE 8080
USER $APP_UID

HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=5 \
    CMD curl -fsS "http://127.0.0.1:${PORT:-8080}/api/health" || exit 1

CMD ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} exec dotnet EotcIcamis.WebApi.dll"]
