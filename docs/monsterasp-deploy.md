# MonsterASP.NET deployment (Free preview)

This guide deploys the LinaKids MVP to MonsterASP.NET without Docker. It is a preview/testing setup, not a production hosting recommendation.

## Target layout

MonsterASP.NET runs one application per website. Use separate websites:

- Frontend: `https://<frontend-hostname>` — Next.js 16, Git deploy type **Node.js SSR app**, project directory `web`.
- API: `https://<api-hostname>` — ASP.NET Core 10, Git deploy type **Build .NET app**, project `src/LinaKids.Api/LinaKids.Api.csproj`.
- Database: one PostgreSQL 18 database, placed in the same datacenter/region as the API website.

The repository is public, so a GitHub personal access token is not required for Git deploy. Never put runtime secrets in this repository.

## 1. Create PostgreSQL

1. In Control Panel open **Databases → Add database**.
2. Select the **Free** database plan.
3. Select **PostgreSQL 18** (currently marked Beta by the provider).
4. Select the same EU datacenter/region as the API website.
5. Create the database.
6. Open the database **Overview** page and copy the connection string from **Local access**. Use that value for the API website only; local access is intended for websites in the same provider network.

Do not put the database password in GitHub or in this document.

## 2. Create and deploy the API website

Create a Free website for the API, preferably using a hostname such as `linakids-api` (the provider must confirm availability).

In **Git deploy**:

- Repository URL: `https://github.com/idevsoftwaregroup/linakids-order-portal.git`
- Branch: `main`
- Deployment type: **Build .NET app**
- Select project: `src/LinaKids.Api/LinaKids.Api.csproj`
- Enable Git deploy, then use **Pull latest → Build & publish**.

In **Scripting → Environment variables**, add:

| Name | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Database` | The PostgreSQL **Local access** connection string copied above |
| `Admin__ApiKey` | A new, unique random secret of at least 32 characters |
| `Cors__Origins__0` | Exact HTTPS origin of the frontend website, e.g. `https://linakids.tryasp.net` |
| `Database__MigrateOnStartup` | `true` for the first start only |

Restart the API application after adding variables. The API applies the committed EF Core migrations when `Database__MigrateOnStartup=true`. After the first successful startup and database verification, set this variable to `false` and restart the API. Set it to `true` again only when a controlled deployment needs to apply new migrations.

The API's `/health` endpoint should return HTTP 200 after startup. Because startup migrations require a database connection, a successful startup also confirms that the connection and initial migration succeeded.

### Private uploads and Data Protection keys

The API now defaults to the provider's private folder outside `wwwroot`:

- `../private/uploads`
- `../private/data-protection-keys`

These paths are not web-accessible and survive Git deployments. Do not override them with a path under `wwwroot`.

## 3. Create and deploy the frontend website

Create a second Free website, using the desired public hostname such as `linakids`.

In **Git deploy**:

- Use the same repository URL and `main` branch.
- Deployment type: **Node.js SSR app**.
- Select the project directory containing `web/package.json` (the `web` directory).
- Enable Git deploy, then **Pull latest → Build & publish**.

The frontend uses `NEXT_PUBLIC_API_URL`. This variable is embedded into the browser bundle at build time. Before building, make sure the build receives the exact API URL, for example:

```text
NEXT_PUBLIC_API_URL=https://<api-hostname>
```

If the provider's Git build does not expose website environment variables to the build process, add a non-secret `web/.env.production` containing that public API URL and commit it before rebuilding. The API URL is public configuration, not a credential. Do not add any API key or database credential to this file.

## 4. HTTPS and verification

Enable HTTPS for both websites and redirect visitors to HTTPS before testing admin login or Web Push.

Verify in this order:

1. Open `https://<api-hostname>/health`; expect HTTP 200 and `status: ok`.
2. Check the PostgreSQL database in the provider's WebPGSQL tool; the EF Core tables should exist.
3. Open `https://<frontend-hostname>`; confirm the order form loads.
4. Sign in to `/admin` using the configured `Admin__ApiKey`.
5. Submit a test order using dummy customer details and non-sensitive sample images. Confirm the order is visible in the admin dashboard and that the private image endpoints require admin authentication.
6. Check browser developer tools to confirm frontend requests go to the configured HTTPS API host and are not blocked by CORS.

Do not use real customer data or real payment receipts during preview testing.

## 5. Free-plan limitations

- PostgreSQL 18 is currently labelled **Beta** by the provider.
- Free websites are stopped after 30 minutes without requests. A later request starts the application again.
- **AlwaysRunning is not available on Free.** LinaKids' notification outbox worker runs inside the API process, so delayed retries and background delivery are not guaranteed while the website is asleep. The durable outbox remains in PostgreSQL and can resume when the API wakes, but this is not reliable continuous background processing.
- The provider describes Free hosting as suitable for testing/preview. Do not treat this deployment as production-ready for real customer orders, personal data or payment receipts.

For reliable background notifications, continuous worker execution and production handling of customer data, use a hosting plan with AlwaysRunning or move the worker to a separate always-on service.
