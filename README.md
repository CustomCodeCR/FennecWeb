# FennecWeb — 2.0.1 (candidate)

Vue 3 + TypeScript + Vite frontend for the independent technology, monitoring and service desk platform serving Dhole, Galago and Pangolin. Uses the original pinned DH design components and theme. This repository is **frontend only**: no .NET project, database migration, server worker, mail transport or backend deployment. The backend will be developed in a separate repository, not created by this change.

## Development
```sh
corepack enable
pnpm install --frozen-lockfile
pnpm dev
pnpm lint && pnpm test && pnpm type-check && pnpm build
```

Development server binds to loopback. With authentication disabled (default), the development-only local preview allows navigation without network requests, production data or writable ticket actions. Preview is not present in a production build. Real authentication remains disabled until the Fennec system and scopes are registered in DholeAuth and the separate backend and same-origin gateway routes are validated.

Current ticket and availability views expect the proposed API in docs/api-contract.md. Remaining menu sections are placeholders. No fabricated live metrics, alerts or actual ticket submission while disconnected. Access token is memory-only; full shared session lifecycle, realtime subscriptions, permissions and backend contract validation remain pending. Local screen lock is not server-side logout.

See docs/architecture.md, design-source.json and release-manifest.json. The existing DholeSystem observer should be reused through the future backend, not duplicated in the browser. Notification destinations belong in protected backend configuration. No DNS, staging or production changes are authorized by this candidate.
