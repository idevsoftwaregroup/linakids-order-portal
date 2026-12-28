# MonsterASP.NET Free deployment (single website)

This deployment profile is designed for the MonsterASP Free limits: **one website, one database, 256 MB RAM and 5 GB website storage**. It is a preview/testing deployment, not a production recommendation for real customer data or payment receipts.

## Architecture

Use one ASP.NET Core 10 website to serve both the API and the static customer/admin UI:

- Website: `https://linakids.tryasp.net` (or the exact hostname created in the Control Panel).
- API: same origin under `/api/*`; health endpoint `/health`.
- Frontend: Next.js is built as a static export and copied into the ASP.NET website's `wwwroot`.
- Database: one PostgreSQL database on the same MonsterASP Free account/datacenter.

This avoids a second website and avoids running a separate Node.js process. The normal Docker/local Next.js SSR configuration remains available; the MonsterASP workflow selects static export only for hosting.

## One-time Control Panel setup

MonsterASP does not expose a public API, CLI or reseller endpoint for creating websites or databases. These resources must be created once in the Control Panel.

### 1. Create the website

1. Open **Websites → Add website**.
2. Select **Free** and choose the hostname `linakids` (or another available name).
3. Select **My own application**; do not install a sample app.
4. Create the website and note its exact HTTPS hostname.

### 2. Create PostgreSQL

1. Open **Databases → Add database**.
2. Select **Free** and **PostgreSQL 18** (if it is offered for the account).
3. Create the database in the same EU region as the website.
4. From the database **Overview**, copy the **Local access** connection string. Do not commit it or send it in chat.

### 3. Enable WebDeploy

1. Open **Websites → linakids → Deploy**.
2. Enable **WebDeploy** in the Visual Studio access card.
3. Record the exact **Website name**, **Server**, **Login**, and **Password** values shown there.
4. Do not use the account Control Panel password as the WebDeploy password.

### 4. Configure GitHub Actions secrets

In GitHub, open **Settings → Secrets and variables → Actions → New repository secret** and create:

| Secret | Value |
|---|---|
| `WEBSITE_NAME` | Website name from the MonsterASP Visual Studio access card |
| `SERVER_COMPUTER_NAME` | Server URL from that card, usually ending in `:8172` |
| `SERVER_USERNAME` | Login from that card |
| `SERVER_PASSWORD` | WebDeploy password from that card |

The workflow `.github/workflows/monsterasp-free.yml` builds and tests the application, builds the frontend as static files, packages both into one ASP.NET deployment, then publishes through WebDeploy. It runs on pushes to `main` and can also be started manually from GitHub Actions.

If these four secrets are absent, CI still builds and tests the package but deliberately skips live deployment.

## Website environment variables

In **Websites → linakids → Scripting → Environment variables**, configure:

| Name | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Database` | PostgreSQL **Local access** connection string |
| `Admin__ApiKey` | New unique random secret, at least 32 characters |
| `Cors__Origins__0` | Exact website origin, e.g. `https://linakids.tryasp.net` |
| `Database__MigrateOnStartup` | `true` for first start only |

Optional integration variables (leave unset until configured with Meta/VAPID credentials):

- `WhatsApp__PhoneNumberId`, `WhatsApp__AccessToken`, `WhatsApp__SellerPhoneNumber`
- `Meta__AppSecret`, `Meta__WebhookVerifyToken`
- `WebPush__PublicKey`, `WebPush__PrivateKey`, `WebPush__Subject`

The UI and API share the same origin, so no public API URL or CORS cross-origin configuration is needed. The configured origin is still used by the API's admin-mutation Origin check.

The application stores uploads in `private/uploads` and Data Protection keys in `private/data-protection-keys` under the application content root. Both folders are outside `wwwroot` and are not served as static files. Keep these folders out of the public static web root. Do not add customer uploads, database credentials, or API keys to Git.

Restart the website after setting variables. On the first successful start, the API applies EF Core migrations. Verify the tables in the database, then set `Database__MigrateOnStartup=false` and restart again.

## HTTPS and verification

On Free, request HTTPS activation from MonsterASP support after the first publish. Enable HTTPS before testing the admin cookie or Web Push.

Verify:

1. `https://<hostname>/health` returns HTTP 200 with `status: ok`.
2. `https://<hostname>/` loads the order form.
3. `https://<hostname>/admin/` loads the seller dashboard.
4. Submit a dummy test order with sample images and confirm it appears in the dashboard.
5. Open the tracking link in a private browser window; it must show only order number and status, not customer PII.
6. Confirm product/receipt images are accessible only after admin authentication.

Use dummy data only. Do not use real customer records or payment receipts on the Free preview environment.

## Free-plan operational limits

- One website, one database (up to 1 GB), 256 MB RAM and 5 GB website storage.
- Free websites stop after 30 minutes without requests. The first request after inactivity starts the application again.
- AlwaysRunning is Premium-only. The notification outbox remains durable in PostgreSQL, but retries/background delivery are not guaranteed while the website is asleep. A newly submitted order wakes the API and starts the worker; notifications should not be treated as a guaranteed real-time service.
- Free hosting is intended for development/testing, has limited traffic, no automatic daily backups, and no production guarantee. Do not handle real customer PII or payment receipts until the service is moved to production-grade hosting with backups, persistent workers, and suitable operational controls.

## Deployment workflow

The GitHub Actions workflow uses MonsterASP WebDeploy, which is supported on Free. This is distinct from MonsterASP's GitHub Git-deploy webhook: automatic GitHub webhook deployment from the Control Panel is Premium-only, while a GitHub Actions workflow can publish through WebDeploy when its four repository secrets are configured.
