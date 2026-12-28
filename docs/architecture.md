# Architecture

## Order lifecycle

`PendingReview -> PaymentApproved | PaymentRejected`

Only the seller/admin can make the payment decision. An uploaded receipt is evidence for manual review, not proof of settlement.

## Guest tracking

Order creation returns:
- a human-readable order number for customer support;
- a cryptographically random tracking token (32 random bytes), shown once.

Only the SHA-256 hash of the token is stored. The public tracking endpoint returns status and the seller's message only; it never returns the customer's name, phone, address, amount, or uploaded files.

## Private uploads

Images are written to a private directory and are not served as static files. Admin image endpoints require the configured admin API key. For production, put the private storage on encrypted persistent storage, scan uploads, enforce request-size limits at the reverse proxy, and use short-lived signed URLs or authenticated streaming.

## Notifications

The initial notifier logs events. Configure a WhatsApp Business Platform integration before production. Business-initiated WhatsApp messages generally require approved templates; free-form text is subject to the 24-hour customer-service window. Keep message delivery asynchronous with retries and an outbox table in the production hardening phase.

## Production hardening before launch

- Replace the bootstrap admin API-key mechanism with proper admin identity, MFA, and role-based authorization.
- Add rate limiting, CAPTCHA/anti-bot protection, request-size limits, and audit logs.
- Add OTP or a verified phone flow if customer-facing tracking needs stronger identity binding.
- Add image content inspection, malware scanning, retention policy, backups, and encryption at rest.
- Add EF Core migrations and automated integration tests.
- Configure HTTPS, CORS, secrets management, monitoring, and WhatsApp templates.
