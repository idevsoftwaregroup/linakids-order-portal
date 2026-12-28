# Architecture

## Order lifecycle

`PendingReview -> PaymentApproved | PaymentRejected`

Only the seller/admin can make the payment decision. An uploaded receipt is evidence for manual review, not proof of settlement.

## Guest tracking

Order creation returns:
- a human-readable order number for customer support;
- a cryptographically random tracking token (32 random bytes), shown once.

Only the SHA-256 hash of the token is stored. The public tracking endpoint returns status and the seller's message only; it never returns the customer's name, phone, address, amount, or uploaded files. Tracking responses are marked no-store.

## Private uploads

Images are written to a private directory and are not served as static files. Admin image endpoints require the configured admin API key. The API checks JPEG, PNG, and WebP file signatures and caps each image at 8 MB. Production still requires encrypted persistent storage, malware scanning, retention policy, and reverse-proxy request limits.

## Notifications

Order creation and status changes enqueue notifications in the same database transaction using a PostgreSQL outbox. A background worker sends approved WhatsApp Cloud API templates and retries failures with exponential backoff (up to 10 attempts). Both templates must be approved in WhatsApp Manager and their language/variable order must match the configured payload. API acceptance is not a delivery receipt; delivery webhooks and operator visibility into exhausted messages remain outstanding. Run a single API worker until distributed outbox claiming is implemented.

## Security controls implemented

- Per-IP order submission rate limit: five submissions per ten minutes.
- Multipart request parsing limit: 17 MB.
- File signature checks against JPEG, PNG, and WebP magic bytes.
- Tracking and admin responses use no-store caching headers.
- Basic security response headers and HSTS outside Development.
- Fixed-time comparison for the bootstrap admin login key.
- Admin session uses an eight-hour HttpOnly, SameSite=Strict cookie; the browser never stores the bootstrap key after login.
- Admin API routes require cookie authentication; the CORS allow-list is explicit and credentials are enabled only for those origins.

## Production hardening before launch

- Replace the single-admin bootstrap login with a full identity provider, MFA, account recovery, and role-based authorization.
- Add CAPTCHA/anti-bot protection and audit logs.
- Add phone OTP if customer tracking needs stronger identity binding.
- Add image decoding limits, malware scanning, backups, and encryption at rest.
- Add EF Core migrations, automated integration tests, and notification outbox/retry processing.
- Configure HTTPS, trusted reverse-proxy headers, CORS, secrets management, delivery webhooks, monitoring, and WhatsApp templates.
