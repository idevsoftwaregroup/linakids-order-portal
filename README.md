# LinaKids Order Portal

A guest-order workflow for purchases that start on Instagram. Instagram remains the product-discovery channel; order submission and follow-up happen on the LinaKids website.

## Current MVP

1. Customer selects a product on Instagram and pays using the seller's existing payment instructions.
2. Customer opens the LinaKids order form and submits the product photo, payment receipt, contact details, shipping address, postal code, and claimed amount.
3. The API stores order data and private image files, then issues an order number and a high-entropy private tracking link.
4. Seller can view orders in the protected dashboard, inspect the images, and manually approve or reject payment.
5. Customer can view status and the seller's message through the private tracking link. No customer account is required.

## Repository layout

- `src/LinaKids.Api` — ASP.NET Core Web API, EF Core, PostgreSQL, private uploads, admin endpoints.
- `web` — Next.js customer order form, tracking page, and seller dashboard.
- `infra` — Docker Compose for local PostgreSQL.
- `docs` — architecture, setup, and security notes.

## Current integration status

- Order submission, PostgreSQL persistence, private image storage, private tracking token, and admin review API are scaffolded.
- The admin dashboard is scaffolded and uses an API key header. Replace this bootstrap mechanism with proper admin authentication and MFA before production.
- WhatsApp and Web Push delivery are not connected yet. The current notifier logs events; WhatsApp Business Platform credentials, approved templates, and delivery/retry handling must be configured in a later integration step.
- The application has not yet been deployed or production-tested.

## Security notes

- Customer accounts are not required.
- The tracking token is random and only its SHA-256 hash is stored. Treat the returned tracking URL as a secret.
- Uploaded images are stored outside the public web root.
- Payment is never auto-approved from an uploaded receipt. A seller must verify the actual bank transaction.
- Never commit real credentials, payment details, customer data, or production uploads.

## Local setup

See [docs/setup.md](docs/setup.md).
