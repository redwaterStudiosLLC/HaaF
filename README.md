# HaaF — History as a Facebook

HaaF is Redwater Studios' public-facing historical exploration and community platform. It enables discovery of historical events, actors, places, and sagas via a newspaper-inspired entry point and navigable relationship mesh.

## Product boundaries

- **HaaS** is the authoritative historical data and causality system. HaaF must not mutate HaaS data directly.
- **HaaF** owns public-user identity/profile, commentary, contributions, attribution and achievement records.
- **Vestigia** is a separate historical exploration experience that may integrate with HaaF's achievement model through explicitly defined interfaces.

## Status

Architecture and initial solution scaffold are being established. The choices below are provisional until reviewed in an ADR:

- Proposed stack: .NET / ASP.NET Core, Blazor UI, relational persistence for community data.
- HaaS integration: read-only client to versioned HaaS API; asynchronous contribution review/ingestion later.
- No database migrations, external secrets, infrastructure deployment or HaaS modifications yet.

## Working agreements

- Changes via feature branches and reviewed pull requests; do not reuse branches from closed/merged PRs.
- CI must build and test the solution before merge.
- Never expose HaaS administrative interfaces, database credentials, or privileged write operations to browsers.
- Preserve immutable provenance linking HaaF contributors to accepted HaaS improvements without exposing personal details publicly by default.

See `docs/architecture/README.md` once the solution scaffold has been added.
