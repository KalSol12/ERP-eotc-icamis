# Deploying EOTC ICAMIS on Render.com

This uses a single Render Docker Web Service (`Dockerfile.render`) plus a managed Render PostgreSQL database (`render.yaml`).
Both the React frontend and the .NET 10 API are served from the **same domain** (for example `https://eotc-icamis.onrender.com`), with automatic HTTPS, automatic database migrations on startup, and zero CORS setup.

## Step 1: Push Your Code to GitHub
Make sure the latest changes (`Dockerfile.render`, `render.yaml`, and the updated `Program.cs`) are committed and pushed to your **`phase-two-backend`** branch:

```powershell
git add Dockerfile.render render.yaml DEPLOY_RENDER.md backend/src/EotcIcamis.WebApi/Program.cs
git commit -m "Add Render single-container deployment"
git push origin phase-two-backend
```

## Step 2: Create the Render Account & Blueprint
1. Go to https://render.com and sign in with **GitHub**.
2. Click **New +** (top right) → **Blueprint**.
3. Select your repository: **`KalSol12/ERP-eotc-icamis`**.
4. Make sure the branch is set to **`phase-two-backend`**.
5. Render will detect `render.yaml` and show two resources:
   - PostgreSQL database: **`eotc-icamis-db`**
   - Web Service: **`eotc-icamis`**
6. Click **Apply**.

## Step 3: Wait for the First Deploy (~5–8 minutes)
Render will:
1. Provision the PostgreSQL database (`eotc-icamis-db`).
2. Build the React frontend (`npm run build`) and .NET 10 backend (`dotnet publish`).
3. Start the container and automatically apply all **9 EF Core migrations**.
4. Seed the permission catalogue, role catalogue, and initial parish/admin account (since `SEED_ON_STARTUP=true`).
5. Check `/api/health` and give you your live URL: `https://eotc-icamis.onrender.com`.

## Step 4: Sign In & Secure Your Account
1. Open your Render URL (`https://<your-service>.onrender.com`).
2. Initial seeded login (only created when the database is empty):
   - **Username:** `admin`
   - **Password:** `Admin@12345`
3. **Immediately change the `admin` password** (or create your real admin user and disable/update the default one).
4. In Render Dashboard → `eotc-icamis` → **Environment**, change `SEED_ON_STARTUP` to **`false`** (keeps startup faster and prevents re-seeding).

## Important Notes about Render Free Plan
- **Sleep on idle:** Free Web Services sleep after ~15 minutes of inactivity; the first visit after sleep takes ~30–60 seconds to wake up.
- **Database expiry:** Render's **free PostgreSQL database expires after 30 days**. Before day 30, upgrade `eotc-icamis-db` to **Starter** in the Render Dashboard to keep your data permanently (and enable backups).
- **Secrets:** `DATABASE_URL` and `Jwt__SigningKey` are managed automatically by Render. Remove the local password from `backend/src/EotcIcamis.WebApi/appsettings.json` when you clean up local config.
