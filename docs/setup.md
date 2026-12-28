# Local setup

## Prerequisites

- .NET 10 SDK
- Node.js 22+
- Docker Compose

## Database

From the repository root:

```bash
docker compose -f infra/docker-compose.yml up -d db
```

## API

```bash
cd src/LinaKids.Api
dotnet restore
```

Create and apply an initial migration:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Set secrets through environment variables (do not commit them):

- `ConnectionStrings__Database`
- `Admin__ApiKey` (use a long random value)
- `Storage__PrivatePath`
- `Cors__Origins__0`

Run:

```bash
dotnet run --urls http://localhost:5080
```

## Web

```bash
cd web
npm install
NEXT_PUBLIC_API_URL=http://localhost:5080 npm run dev
```

Open http://localhost:3000.

## WhatsApp Cloud API setup

The API now contains a configurable WhatsApp Cloud API template sender. It does not send anything until the following server-side environment variables are set:

- `WhatsApp__PhoneNumberId`: the Meta WhatsApp Business phone-number ID (not the displayed phone number).
- `WhatsApp__AccessToken`: a server-side access token with permission to send WhatsApp messages.
- `WhatsApp__SellerPhoneNumber`: seller's recipient number in international format.
- `WhatsApp__ApiVersion`: a currently supported Meta Graph API version.
- `WhatsApp__LanguageCode`: template language code, default `fa`.
- `WhatsApp__NewOrderTemplate`: approved template name for seller notifications.
- `WhatsApp__OrderStatusTemplate`: approved template name for customer updates.

Create and get approval for two utility templates in WhatsApp Manager before enabling delivery:

1. Seller template `linakids_new_order`: six body text variables, in this order: order number, customer full name, customer phone, claimed amount in Rials, postal code, full address.
2. Customer template `linakids_order_status`: three body text variables, in this order: order number, Persian status text, seller message.

Template names, parameter counts, language, and order must exactly match the approved templates. Customer phone numbers are normalized for Iranian local numbers beginning with `0` by replacing the leading zero with `98`; international numbers should include their country code. Never put access tokens in frontend variables or source control.

A successful API response means Meta accepted the message request; it is not proof of delivery. Delivery webhooks, durable retries/outbox, and monitoring are still required for production reliability.

## Current implementation boundary

Guest order submission, private image storage, random tracking links, admin review endpoints, basic per-IP order rate limiting, image signature checks, and the configurable WhatsApp sender are implemented. The seller dashboard still uses a bootstrap API key; replace it with proper admin identity and MFA before production. Web Push, delivery webhooks, durable notification retries, malware scanning, and production deployment/testing are not implemented.
