# Deployment Guide — FoodBudget

FoodBudget is designed to run as a single container or process using **SQLite**, fitting within a **0–100 PLN** budget.

## 1. Local Docker Build & Run

```bash
docker build -t foodbudget:latest .
docker run -d \
  --name foodbudget \
  -p 8080:8080 \
  -v foodbudget_data:/app/data \
  foodbudget:latest
```

Verify health check:

```bash
curl http://localhost:8080/health
# {"status":"ok"}
```

## 2. Low-Cost / Free Hosting Options

1. **Hetzner / Oracle Cloud Free Tier / Cheap VPS (~20 PLN/mo) + Caddy (HTTPS/HSTS)**:
   - Install Docker and Caddy on Ubuntu.
   - Run the `foodbudget` container bound to `127.0.0.1:8080` with `-v /var/lib/foodbudget:/app/data`.
   - Caddy automatically provisions Let's Encrypt TLS certificates and forwards `X-Forwarded-Proto: https`:
     ```caddyfile
     your-domain.example {
         reverse_proxy 127.0.0.1:8080
     }
     ```
2. **Fly.io / Railway / Coolify**:
   - Deploy directly from the `Dockerfile`.
   - Mount a persistent volume at `/app/data` so the SQLite database survives restarts and deployments.
   - Set health check path to `/health` on port `8080`.

## 3. HTTPS & HSTS

- `Program.cs` enables `UseForwardedHeaders` (`XForwardedFor | XForwardedProto`) and `UseHsts()` when `ASPNETCORE_ENVIRONMENT=Production`.
- Keep TLS termination at the reverse proxy (Caddy/Nginx/Cloudflare) and never commit real connection strings or secrets.

## 4. SQLite Backup & Restore

Run daily via cron on the host:

```bash
0 3 * * * /opt/foodbudget/scripts/backup-sqlite.sh /var/lib/foodbudget/foodbudget.db /var/backups/foodbudget
```

On Windows:

```powershell
.\scripts\backup-sqlite.ps1
```

To restore from a backup:
1. Stop the container/service.
2. Replace `foodbudget.db` (and remove stale `.db-shm` / `.db-wal` files if present).
3. Start the container/service.
