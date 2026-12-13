# Fennec architecture — frontend boundary

FennecWeb is a standalone Vue 3 frontend. The separate future backend owns all business and operational logic: ticket state, SLA, incident correlation, monitoring, telemetry ingestion, database, audit, email and Redis Streams Outbox/Inbox. The browser consumes protected same-origin APIs through DholeApiGateway and authorized SignalR subscriptions, never connects directly to databases, Redis, SMTP, Docker or privileged hardware.

Reuse the pinned original DH UI and the existing DholeSystem observer. Integrate with shared DholeAuth, Notifications, Storage and AuditLogs through the future backend. Emergency access/watchdog must be hosted independently where appropriate. Proposed host: it.logisticacastrofallas.com; not configured.

## Frontend phases
1. Vue shell, local read-only preview, ticket form/list and availability view (candidate).
2. Shared Auth session lifecycle, scoped routes, API integration and tenant isolation.
3. Service Desk: ticket detail, assignment, comments, attachments, SLA, escalation and history.
4. SignalR authorized resource invalidations, reconnect, deduplication and REST reconciliation.
5. Monitoring, incident dashboard, infrastructure, observability, realtime, DevOps, security, assets, backup, knowledge base, status, automation and configuration.
6. Browser tests, accessibility, responsive and light/dark visual verification, staging and authorized production promotion.

See docs/api-contract.md for proposed API shapes. No backend code belongs in this repository. A separate backend project may reuse the historical 2.0.0 candidate as a starting point only after review. The historical public website remains recoverable in Git; do not repoint its host without a dependency review.
