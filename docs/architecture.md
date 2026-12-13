# Fennec architecture

Fennec is the independent IT platform; ERP Dhole, Courier Galago and public Pangolin retain their purposes. Shared identity, storage, audit, notifications, Redis Streams, SignalR and DH design. Deploy separately from DholeWeb, with independent emergency monitor and restricted emergency access. Proposed host it.logisticacastrofallas.com; no DNS changes.

## Release stages
1. Ticket foundation, scoped APIs and monitoring probes (this candidate).
2. Register Fennec in Auth and Gateway; migrate authorized TI roles; own-ticket access with account and tenant isolation; integrate session revocation and MFA. Complete tickets: assignment, comments, attachments, status history, SLA, escalation and user validation.
3. Publish transaction outbox to Redis Streams with stable event IDs, Inbox idempotence, retry/DLQ, SignalR resource authorization and REST reconciliation; use DholeNotificationsService for alert open/recovery, ticket and SLA messages. TO and CC supplied through protected deployment settings; do not commit real addresses. Deduplicate and correlate incidents; only mark email sent after provider delivery confirmation.
4. Infrastructure agent with read-only least privilege; telemetry SDK; logs, metrics, traces and redaction; Docker, iDRAC, storage, databases, workers, integrations.
5. DevOps, security, assets, CMDB, backups, knowledge base, remote assistance, status page and AI. No privileged remediation without approval.
6. Independent watchdog and delivery path outside the primary server, backup restore tests, staging acceptance and approved production promotion.

## API scopes (proposed, not registered)
| Method | Endpoint | Scope |
|---|---|---|
| GET | /api/fennec/tickets/mine | fennec.support.tickets.view-own |
| GET | /api/fennec/tickets | fennec.support.tickets.view |
| POST | /api/fennec/tickets | fennec.support.tickets.create |
| PATCH | /api/fennec/tickets/{id}/status | fennec.support.tickets.edit-status |
| GET | /api/fennec/monitoring/targets | fennec.monitoring.targets.view |

No hard deletion of tickets; cancel via audited transition. Health checks disclose no internal details. Admin ticket read and status edit must only be issued to authorized TI personnel. No external tenant traffic until ownership/organization checks are expanded.

## Operational boundary
This repository contains a transitional API project to validate the foundation; extract it to a dedicated service repository before release if required by ecosystem policy. The old public Fennec may have consumers; its routes, domain and content must be inventoried before any cutover. Do not deploy replacement over legacy ingress. No force push or production workflow.

## Existing monitoring integration
The current DholeSystem manifest contains observerIndependentRelease and observerRuntimeRepair records. Do not replace existing monitoring. Consume its authenticated snapshots, inventory and realtime contracts after auditing actual endpoints and retention; only probe targets not covered by the existing observer or intentional independent checks. Historical verification is not proof of current availability. Alert recipients remain unconfigured until the protected notification pipeline and watchdog are validated.
