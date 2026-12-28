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

- Guest order submission, PostgreSQL persistence, private image storage, private tracking token, and manual admin review API are implemented.
- Uploads are limited to JPEG/PNG/WebP signatures and 8 MB per image; order submission has a basic per-IP rate limit.
- The admin dashboard exchanges a bootstrap key for an eight-hour HttpOnly, SameSite=Strict cookie session. Full identity-provider integration and MFA remain future production hardening.
- A configurable WhatsApp Cloud API template sender and PostgreSQL transactional outbox with exponential retries are implemented. Delivery remains inactive until Meta credentials, a seller recipient, and approved templates are configured.
- The signature-validated Meta webhook persists sent/delivered/read/failed callbacks, and the admin dashboard displays delivery history.
- Customers can opt into Web Push from their private tracking page. Push subscriptions are associated with the order's hashed tracking token; Data Protection keys must be persisted across container restarts.
- The application has not been deployed or production-tested. A successful CI run and end-to-end validation are required before production use.

## Security notes

- Customer accounts are not required.
- The tracking token is random and only its SHA-256 hash is stored. Treat the returned tracking URL as a secret.
- Uploaded images are stored outside the public web root.
- Payment is never auto-approved from an uploaded receipt. A seller must verify the actual bank transaction.
- Notification delivery is asynchronous and at-least-once. A provider may accept a message immediately before the worker crashes, which can cause a duplicate retry.
- The admin bootstrap-key session is an interim control, not a substitute for production identity management and MFA.
- Never commit real credentials, payment details, customer data, or production uploads. Public source code is fine; all production secrets and customer records must remain outside Git.

## Local setup

See [docs/setup.md](docs/setup.md).

## MonsterASP Free hosting

For the one-website/one-database MonsterASP Free deployment, see [docs/monsterasp-deploy.md](docs/monsterasp-deploy.md). The frontend is statically exported and served by the ASP.NET Core website; the API uses the same origin. GitHub Actions builds, tests and publishes through WebDeploy when its four MonsterASP repository secrets are configured. Free hosting remains a preview/testing environment; background workers can pause after 30 minutes of inactivity.
