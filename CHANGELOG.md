# Changelog

## 2.0.1 — candidate, 2026-12-13

- Make FennecWeb frontend-only; remove transitional .NET API, SQL, workers and backend integration tests from the current tree. Prior commit remains in history, not a released backend.
- Limit CI to Vue/TypeScript, design and build validation; enforce repository boundary via tests.
- Add development-only read-only local preview and document proposed remote API contract. No new DH components, no production access or deployment.

## 2.0.0 — candidate, 2026-12-13

### Breaking
- Replace the legacy public website in the candidate tree with Fennec IT. Preserve Git history; production and staging are not promoted.

### Added
- Vue/TypeScript foundation with unmodified DH components and theme.
- Protected .NET 10 ticket create/list/status endpoints, PostgreSQL schema, transactional outbox, optimistic concurrency and idempotency.
- Configurable HTTPS availability probes with consecutive-failure/recovery logic and deduplicated incidents.
- Candidate manifest and CI validation; production routing, Auth registration, Redis publication/consumption, SignalR, notifications and other modules remain gated.

- Add isolated PostgreSQL API integration tests for scope authorization, ownership, retry idempotency, status revision and outbox. Document reuse of existing DholeSystem observer; clear ticket drafts on local session lock.
