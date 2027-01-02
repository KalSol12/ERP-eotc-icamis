# Deploying EOTC ICAMIS (Docker + Nginx + PostgreSQL)

This setup runs four containers on a Linux VPS:
- `db`: PostgreSQL 16 (persisted in the `postgres_data` volume, not exposed publicly)
- `migrator`: One-shot runner that applies all 9 EF Core DbContext migrations before the API starts
- `backend`: ASP.NET Core (.NET 10) API on internal port `8080`
- `frontend`: Nginx serving the built React SPA and reverse-proxying `/api/` to `backend:8080`

## 1. VPS Prerequisites
- Ubuntu 22.04/24.04 (or similar Linux VPS) with at least 2 GB RAM (4 GB recommended for Docker builds)
- Open firewall ports `22`, `80`, and `443`
- Docker Engine + Docker Compose plugin (`docker compose version`)
- Domain DNS `A` record pointing to the VPS IP (needed for HTTPS)

## 2. Clone and Configure Secrets
```bash
git clone https://github.com/KalSol12/ERP-eotc-icamis.git
cd ERP-eotc-icamis
cp .env.example .env
```

Edit `.env` and set strong random values for:
- `POSTGRES_PASSWORD` (e.g. `openssl rand -base64 24`)
- `JWT_SIGNING_KEY` (minimum 32 chars, e.g. `openssl rand -base64 48`)

`.env` is gitignored — never commit it.

## 3. Build, Migrate, and Start
```bash
docker compose up -d --build
```

Check status and logs:
```bash
docker compose ps
docker compose logs -f migrator
docker compose logs -f backend
```

Verify the health endpoint:
```bash
curl http://localhost/api/health
```

## 4. Enable HTTPS (Let's Encrypt / Certbot)
1. Replace `YOUR_DOMAIN` inside `deploy/nginx/default.ssl.conf.example`.
2. Issue your certificate using the shared webroot volume:
   ```bash
   docker run --rm \
     -v "$(pwd)_certbot_www:/var/www/certbot" \
     -v "$(pwd)_certbot_certs:/etc/letsencrypt" \
     certbot/certbot certonly --webroot \
     -w /var/www/certbot \
     -d YOUR_DOMAIN \
     --email you@example.com --agree-tos --no-eff-email
   ```
   *(Check exact volume names with `docker volume ls` — Docker prefixes them with the folder name.)*
3. Activate the SSL config and reload Nginx:
   ```bash
   cp deploy/nginx/default.ssl.conf.example deploy/nginx/default.conf
   # edit YOUR_DOMAIN in deploy/nginx/default.conf
   docker compose exec frontend nginx -t
   docker compose exec frontend nginx -s reload
   ```
4. For renewals, run the same `certbot/certbot renew` command via cron followed by `docker compose exec frontend nginx -s reload`.

## 5. Updating the Deployment
```bash
git pull
docker compose up -d --build
```
The `migrator` service runs automatically before the new `backend` container starts.

## 6. Database Backups
```bash
docker compose exec -T db pg_dump -U "$POSTGRES_USER" "$POSTGRES_DB" > "backup-$(date +%F).sql"
```
Keep backups off the VPS (e.g. encrypted object storage).

## Important Security Notes
1. **Remove local secrets from `backend/src/EotcIcamis.WebApi/appsettings.json`**: That tracked file currently contains a local PostgreSQL password and a placeholder JWT key. In Docker, environment variables override both, so production is isolated — but you should remove the password from Git history / `appsettings.json` and use `dotnet user-secrets` locally as documented in `README.md`.
2. **Initial data / admin account**: Automatic demo seeding (`PlatformSeeder` and `POST /api/dev/seed`) only runs when `ASPNETCORE_ENVIRONMENT=Development`, so it is disabled in production. On a brand-new production database, seed the permission/role catalogue and create your real admin account with a strong password before opening the app publicly.
3. **Swagger in production**: `app.UseSwagger()` in `Program.cs` currently runs in all environments. Consider restricting it to Development once you finish initial deployment testing.
