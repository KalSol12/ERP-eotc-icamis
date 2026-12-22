# EOTC ICAMIS frontend

## Local development

From the repository root, start the API in one terminal:

```powershell
dotnet run --project backend/src/EotcIcamis.WebApi
```

In another terminal, install the frontend dependencies and start Vite:

```powershell
cd frontend
npm ci
npm run dev
```

The Vite development server proxies `/api` requests to `http://localhost:5093`, matching the API's default HTTP launch profile. The signed-in session is kept in memory; reloading the page requires signing in again.

The Governance & Administration workspace is available to accounts with Governance page permissions. It provides policies and approval actions, meetings, decisions, compliance, correspondence, governance record metadata, and a read-only list of councils from Organization.
