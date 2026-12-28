# LinaKids Order Portal

A guest-order workflow for Instagram-originated purchases.

## MVP workflow

1. A customer selects a product on Instagram and pays using the seller's existing payment instructions.
2. The customer opens the LinaKids order form and submits product photo, payment receipt, contact details, shipping address, postal code, and claimed amount.
3. The API stores the order and private image files, then creates a unique tracking code.
4. The seller receives a WhatsApp order notification (when WhatsApp Cloud API credentials are configured).
5. The seller reviews the receipt and manually approves or rejects payment in the protected admin dashboard.
6. The customer can check order status using the tracking code and a one-time verification code sent to their phone. The seller can send a custom message through WhatsApp and the order status page.

## Repository layout

- `src/LinaKids.Api` — ASP.NET Core Web API, EF Core, PostgreSQL, private uploads, admin endpoints.
- `web` — Next.js customer order form, tracking page, and seller dashboard.
- `infra` — Docker Compose for local development.
- `docs` — architecture, setup, and security notes.

## Security notes

- Customer accounts are not required.
- Tracking codes alone do not reveal personal information; tracking requires phone verification.
- Uploaded images are stored outside the public web root.
- Payment is never auto-approved from an uploaded receipt. A seller must verify the actual bank transaction.
- Never commit real credentials, payment details, customer data, or production uploads.

## Status

Initial MVP scaffold. Configure secrets and follow the setup guide before exposing the service publicly.
