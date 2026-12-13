# Fennec IT — 2.0.0 (candidate)

Independent technology and support platform for Dhole, Galago and Pangolin. Replaces the legacy Fennec public website **only in this feature branch**. No deployment is authorized by this candidate. Do not point an existing public website host to this application.

## Scope of this initial candidate
- Vue + TypeScript UI with exact DH design-source copies. No new shared component.
- .NET 10 API with individually protected ticket creation, own/admin lists, status transitions, PostgreSQL migration, history, idempotency, transactional outbox and monitoring endpoint.
- Internal availability worker: trusted operator-supplied HTTPS targets; three consecutive failures open an incident, two successes recover it. No arbitrary URL endpoints. Single worker instance until distributed leases are implemented.
- Authentication UI is disabled by default. Existing DholeAuth login contract is called only when explicitly enabled and Fennec registration is validated. Token lives in memory; refresh, server-side logout, forced password change and full session integration are pending. The local lock is not server-side logout.

## Development
```sh
corepack enable
pnpm install --frozen-lockfile
pnpm lint && pnpm test && pnpm type-check && pnpm build
dotnet build services/FennecSupport/FennecSupport.csproj
dotnet run --project services/FennecSupport -- --self-test
````

Provision an isolated PostgreSQL database, apply services/FennecSupport/db/001_initial.sql with a migration role, and supply runtime environment variables Postgres__ConnectionString, Auth__Jwt__Issuer, Auth__Jwt__Audience, Auth__Jwt__SecretKey. Never commit secrets. API readiness checks schema. Use HTTPS/authorized same-origin gateway routing in staging; do not expose directly. Set Monitoring__Enabled=true and Monitoring__Targets__0__Id and Monitoring__Targets__0__Url only in protected deployment configuration. No production target is configured here.

## Release gates (not complete)
Auth system registration and roles/scopes, API Gateway routes, tenant/client isolation for external ticket submission, Redis Streams Outbox/Inbox dispatcher and SignalR invalidation with reconnect and reconciliation, Notifications TO/CC in protected runtime configuration, emergency watchdog, independent infrastructure, audit ingestion, ticket comments/attachments/SLA/assignment/admin UI, incident dashboard, all additional technical modules, actual integration tests, staging and production approval. No alerts are sent by this candidate. Outbox is persisted, not dispatched. Keep email recipients outside this public repository. See docs/architecture.md and release-manifest.json.

Existing DholeSystem observer: the central manifest records an independent observer and historical runtime verification of 39 components and 17 workers on 2026-12-07, but no verified alert recipients or long-term persistence. Reuse and validate its existing feed before enabling Fennec probes for Dhole/Galago. The new HTTPS probe worker is a disabled complementary capability (e.g. Pangolin or independent checks), not a replacement of the deployed observer.

CI also runs an isolated PostgreSQL integration test with synthetic JWTs and no production access. Validate its final workflow status before promotion.
