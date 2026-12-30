# HaaF Foundation
Version 0.2 | 2026-12-30 | Project inception
Owner: Mikael; coordination: Amanda; architecture: Arch-Nemesis; implementation: Codex.

## Objective and founder decisions
Build an independently functioning authenticated HaaF prototype using CesiumJS, with real temporal geospatial data accessed through the HaaS API. Use invitation-only local HaaF accounts initially, not a shared RWS identity service. No public self-registration. Establish an independent HaaF database modeled on HaaS domain semantics with private/public visibility and ownership. HaaF is experience-first: Earth is the initial visual entry point; selecting an Event opens its Newspaper story. Validate customer behavior after initial release rather than blocking discovery on prelaunch research.

## Proposed work packages (not assigned UC IDs)
1. Application foundation: inspect existing HaaF solution and reuse established conventions; independent configuration and releases.
2. Identity: local accounts, persistent UserId, login/logout, invitation-based account provisioning; ASP.NET Core Identity is the recommended implementation candidate. Founder requires invitation-only accounts. Proposed implementation: authorized administrator issues expiring, single-use invitations; enforce redemption server-side and reject uninvited registration. Protect page and backing endpoints server-side. Secure credential hashing, session management, CSRF protection, rate limiting and recovery appropriate to deployment.
3. Database: independent migrations; use HaaS domain model as reference, not a wholesale copy or replication. Distinguish User from Actor, native entities from external HaaS references, ownership from visibility and edit permissions. Support private/public records and provenance. Recommend private-by-default personal records pending founder confirmation. Enforce authorization on all reads/writes, including related entities and search. No cross-database access or migrations.
4. HaaS integration: inventory existing versioned API contracts and test temporal/geospatial retrieval, stable IDs, Event/Actor/Location relationships and pagination. All HaaS access through API; no HaaF-specific logic in HaaS. Preserve backward compatibility; substantial breaking changes require new API version. Use server-side credentials and bounded time/viewport queries where supported. If required contracts are absent, pull Andon and propose separate HaaS work; do not silently alter HaaS.
5. CesiumJS prototype: real Earth, camera controls, supported point/polygon/multiple-location rendering, time filtering, selection and performance measurements. No fabricated geography. Evaluate imagery/terrain licensing, attribution, delivery costs, mobile and WebGL fallback. No paid Cesium ion commitment. Keep visualization state independent of renderer.
6. Event exploration: selection opens preliminary Newspaper story with date, description, Actors and evidence where available; direct Newspaper navigation is a candidate.
7. Historical Trace: backward traversal of supported relationships, preserving direction and distinguishing causality from other associations; bounded progressive expansion, no invented links.
8. Application shell: experience-first globe, left navigation and upper-right featured Sagas; responsive/accessibility considerations. Exact layout remains exploratory.
9. Operational foundation: configuration/secrets, logging without sensitive data, health checks, tests, independent deployment readiness and graceful handling of HaaS unavailability. No production deployment or spending implied.

## Proposed acceptance gates
- Invited local account can authenticate and log out; uninvited registration and unauthorized page/API access denied. Test expired and reused invitations.
- CesiumJS interactive globe renders real HaaS Events with supported geography; temporal filtering works and selection displays story.
- Historical Trace demonstrates supported backward traversal, subject to available API contracts.
- HaaF native entities have ownership and private/public visibility; cross-user access tests demonstrate private records cannot leak and public visibility does not grant edit rights.
- HaaS API contract tests pass; HaaF has no direct HaaS database access and no coupled migrations/releases.
- HaaS outage handled gracefully; HaaF outage cannot disrupt HaaS.
- Record prototype performance, imagery licensing and costs, test results and remaining limitations. Merge is not operational acceptance.

## Deferred
Earth-to-graph morphing, graph database selection, advanced caching, awards, comments, contributor attribution, Vestigia integration, shared identity, personalized Newspaper and chat. Preserve these in product discovery; do not implement prematurely.

## Governance
Founder-approved: project name, CesiumJS prototype, HaaS temporal geospatial API integration, login gate, invitation-only local HaaF accounts and independent HaaS-inspired database with ownership/visibility. Other work packages, implementation choices and acceptance details are proposed for review. Decompose into UCs after review; pull Andon on material ambiguity or missing contracts. Use fresh branches and PRs; no commits to closed/merged PR branches. Strategic product documents remain separate from operational project documentation. Related discovery: HaaS PRs #626 and #627; this project does not migrate or modify those documents.
