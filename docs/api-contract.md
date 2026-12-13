# Proposed Fennec API contract (not implemented in FennecWeb)

All requests use same-origin HTTPS gateway. Auth registration for system `fennec` must precede enablement. Authorization and tenant/resource access are enforced server-side, independently of frontend controls.

| Method | Route | Scope |
|---|---|---|
| POST | /api/auth/login | Existing Auth contract; Fennec system access |
| GET | /api/fennec/tickets/mine?page=1&pageSize=25 | fennec.support.tickets.view-own |
| GET | /api/fennec/tickets | fennec.support.tickets.view |
| POST | /api/fennec/tickets | fennec.support.tickets.create |
| PATCH | /api/fennec/tickets/{id}/status | fennec.support.tickets.edit-status |
| GET | /api/fennec/monitoring/targets | fennec.monitoring.targets.view |

Login request: email, password, system. Response: accessToken, accessTokenExpiresAt, mustChangePassword (compatible with DholeAuth envelope). Ticket creation request: subject, description, system, operationId (UUID); stable operationId for safe retry. List response: items with id, number, subject, system, status, revision, createdAt; page and pageSize. Ticket creation response: id, number, created. Status change: status, revision; reject stale revision and invalid transition. Monitoring response: items with id, state, checkedAt. The frontend currently consumes own list, creation and availability; admin list and status change are future UI contracts.

Return 401 for invalid session, 403 for unauthorized scope/resource, 409 for revision or operation conflicts, and safe errors without sensitive data. Define a versioned SignalR event contract and authorize resource subscriptions in the backend. Notifications, recipients, persistence and monitoring are backend responsibilities. No live contract verified yet.
