# Setup and deployment

## Prerequisites

- .NET 10 SDK (for migrations/local API development)
- Node.js 22+ (for local web development)
- Docker Compose v2

## Docker Compose deployment

From the repository root:

1. Copy `.env.example` to `.env`.
2. Set unique, strong values for `POSTGRES_PASSWORD` and `ADMIN_API_KEY`. Keep `.env` out of source control.
3. Set `NEXT_PUBLIC_API_URL` to the API URL reachable by the customer's browser. For local use, keep `http://localhost:5080`.
4. Start PostgreSQL:

```bash
docker compose -f infra/docker-compose.yml up -d db
```

5. Apply the committed initial EF Core migration before starting the API. Set the same connection string as the Compose database first.

Bash:
```bash
export ConnectionStrings__Database="Host=localhost;Port=5432;Database=linakids;Username=linakids;Password=YOUR_POSTGRES_PASSWORD"
cd src/LinaKids.Api
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update
cd ../..
```

PowerShell:
```powershell
$env:ConnectionStrings__Database = "Host=localhost;Port=5432;Database=linakids;Username=linakids;Password=YOUR_POSTGRES_PASSWORD"
Set-Location src/LinaKids.Api
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update
Set-Location ../..
```

The initial migration and EF model snapshot are committed under `src/LinaKids.Api/Migrations`. Do not create a second initial migration on a fresh database.

6. Build and start the full stack:

```bash
docker compose -f infra/docker-compose.yml up --build -d
```

- Web: http://localhost:3000
- API health: http://localhost:5080/health
- API Swagger (Development environment only): run the API in Development to expose Swagger UI.

The PostgreSQL data and private uploads are persisted in named Docker volumes. Back up both volumes. For production, put the stack behind HTTPS reverse proxy, restrict direct access to the API port, configure trusted proxy headers, and use managed secrets/storage.

## Local development without the web container

Start PostgreSQL as above, apply the EF migration, then run the API:

```bash
cd src/LinaKids.Api
dotnet run --urls http://localhost:5080
```

In another terminal:

```bash
cd web
npm install
NEXT_PUBLIC_API_URL=http://localhost:5080 npm run dev
```

On PowerShell, set the variable before starting Next.js with:

```powershell
$env:NEXT_PUBLIC_API_URL = "http://localhost:5080"
npm run dev
```

## WhatsApp Cloud API setup

Generate a VAPID key pair once (for example with `npx web-push generate-vapid-keys`) and set `WEBPUSH_PUBLIC_KEY` and `WEBPUSH_PRIVATE_KEY` in the server `.env`. Never expose the private key to the browser or commit it. The customer tracking page displays an opt-in button; push requires HTTPS (except localhost development). Browser subscriptions are bound to the private order token, whose protected copy is encrypted by ASP.NET Core Data Protection. Keep the `linakids-dpkeys` Docker volume backed up; losing it invalidates protected tokens stored for push subscriptions.\n\nThe API includes a configurable WhatsApp Cloud API template sender. It does not send anything until the following server-side environment variables are set:

- `WHATSAPP_PHONE_NUMBER_ID`: the Meta WhatsApp Business phone-number ID (not the displayed phone number).
- `WHATSAPP_ACCESS_TOKEN`: a server-side access token with permission to send WhatsApp messages.
- `WHATSAPP_SELLER_PHONE_NUMBER`: seller's recipient number in international format.
- `WHATSAPP_API_VERSION`: a currently supported Meta Graph API version.
- `WHATSAPP_LANGUAGE_CODE`: template language code, default `fa`.
- `WHATSAPP_NEW_ORDER_TEMPLATE`: approved template name for seller notifications.
- `WHATSAPP_ORDER_STATUS_TEMPLATE`: approved template name for customer updates.
- `META_APP_SECRET`: Meta App Secret used to validate `X-Hub-Signature-256` on incoming callbacks.
- `META_WEBHOOK_VERIFY_TOKEN`: a separate random secret used for the initial webhook challenge.

Create and get approval for two utility templates in WhatsApp Manager before enabling delivery:

1. Seller template `linakids_new_order`: six body text variables, in this order: order number, customer full name, customer phone, claimed amount in Rials, postal code, full address.
2. Customer template `linakids_order_status`: three body text variables, in this order: order number, Persian status text, seller message.

Template names, parameter counts, language, and order must exactly match the approved templates. Customer phone numbers are normalized for Iranian local numbers beginning with `0` by replacing the leading zero with `98`; international numbers should include their country code. Never put access tokens in frontend variables or source control.

Configure the Meta WhatsApp webhook callback URL as `https://YOUR_API_HOST/api/webhooks/whatsapp`, subscribe to the `messages` webhook field, and set the same random verify token in Meta and `META_WEBHOOK_VERIFY_TOKEN`. The GET endpoint completes Meta's challenge; POST callbacks are accepted only after HMAC-SHA256 validation against `META_APP_SECRET`. Delivery status callbacks are currently validated and written to API logs (recipient numbers are masked); they are not yet persisted in the database or displayed in the dashboard. Keep both Meta secrets server-side.

Order submission and notification enqueueing are committed in the same PostgreSQL transaction. A background worker retries provider failures with exponential backoff (up to 10 attempts) and marks exhausted messages as failed. A successful API response means Meta accepted the message request; it is not proof of delivery. The webhook receiver validates Meta signatures, stores each provider message status idempotently, and exposes the latest callbacks in the admin dashboard. Web Push uses VAPID and browser subscriptions linked to the secret tracking token; subscription tracking tokens are protected with ASP.NET Core Data Protection keys persisted in a dedicated Docker volume. Run one API worker instance unless distributed outbox claiming/locking is added.

## Current implementation boundary

Guest order submission, private image storage, random tracking links, admin review endpoints, basic per-IP order rate limiting, image signature checks, a configurable WhatsApp sender, and Docker Compose services for PostgreSQL/API/web are implemented. The seller dashboard exchanges the bootstrap admin key for an eight-hour HttpOnly, SameSite=Strict cookie session. The key is not retained in browser storage or sent on every request. Mutating admin requests must include an exact allowlisted `Origin`; the API rejects missing or untrusted origins. This is a single-admin bootstrap mechanism, not full identity management or MFA. Configure a strong `Admin__ApiKey`; use HTTPS in production. Web Push subscription and delivery, persistent Data Protection keys, signed Meta WhatsApp webhook verification, durable delivery-status records, and admin visibility are implemented. Push requires VAPID keys and HTTPS in production. Malware scanning, full identity/MFA, and production deployment/testing remain outstanding. Admin notification history is available through `GET /api/admin/notifications`; exhausted messages can be manually re-queued with `POST /api/admin/notifications/{id}/retry`.
