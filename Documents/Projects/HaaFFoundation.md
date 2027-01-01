# HaaF Foundation
Version 0.4 | 2027-01-01 | Stage 1 POC accepted and closed; Stage 2 remains separate follow-on work
Owner: Mikael; coordination: Amanda; architecture: Arch-Nemesis; implementation: Codex.

## Objective and founder decisions
Build an independently functioning authenticated HaaF prototype using CesiumJS, with real temporal geospatial data accessed through the HaaS API. Use invitation-only local HaaF accounts initially, not a shared RWS identity service. No public self-registration. Establish an independent HaaF database modeled on HaaS domain semantics with private/public visibility and ownership. HaaF is experience-first: Earth is the initial visual entry point; selecting an Event opens its Newspaper story. Validate customer behavior after initial release rather than blocking discovery on prelaunch research.

## Stage 1 closure — founder decision, 2027-01-01

Mikael accepts and closes the POC: technical viability has been demonstrated. The acceptance report in PR #21 records 35 passing tests and successful build; founder separately verified desktop browser operation and accepted clustering/label behavior. Reported tests were not independently rerun by the reviewer. Private/public entity ownership, Historical Trace and production performance testing are outside POC scope. The unmeasured browser performance baseline is not a closure dependency; retain the evidence gap for later measurement.

Imagery licensing is transferred to a separate open compliance follow-up, not waived. Amanda tracks the existing Esri inquiry and written confirmation of permitted internal development use, public application rights, attribution, quotas and costs. No license grant is inferred; do not use imagery beyond established permissions, and do not release externally until rights are established. Use an appropriately licensed alternative if necessary. No paid commitment authorized.

Stage 1 founder acceptance is distinct from PR integration and production readiness. Outstanding PRs follow normal review and merge governance. Stage 2 is follow-on work, not a condition of POC closure.

## Delivery stages
Stage 1 — Proof of concept (POC): validate CesiumJS, real HaaS temporal geospatial API data, Event selection and basic details in the authenticated Foundation environment. Retain the existing identity, database, integration and operational requirements; detailed allocation of remaining work packages is subject to review.

Stage 2 — Historical exploration workspace: immediately after POC acceptance, implement the founder-endorsed desktop mockup and dark visual frame:
- Persistent left product navigation.
- Dominant central interactive Earth globe with Event presentation and temporal controls.
- Event details panel directly below the globe, with preliminary Newspaper-style content and supported historical exploration.
- Three stacked right-hand discovery panels: Sagas (upper), Actors (middle), Places (lower), each with independent search and illustrative or relevant results.
- Dark charcoal/midnight-blue visual direction; restrained highlights, subtle borders and readable typography. Exact palette, dimensions, entity colors and typography remain design candidates.

Proposed behavior: selecting a discovery result focuses the relevant historical context on the globe where supported; contextual suggestions follow the selected Event while independent searches permit unrelated exploration. Preserve selection and distinguish missing geography. Provide responsive and accessible layouts, including keyboard navigation. Stage 2 acceptance should demonstrate the six-region workspace, independent searches, Event selection updating details, and usable dark-theme contrast. Do not fabricate search results or historical connections; pull Andon for missing API contracts. Navigation to deferred products and features may remain unimplemented; this stage does not authorize graph morphing, comments, awards or Vestigia integration.

## Proposed work packages (not assigned UC IDs)
1. Application foundation: inspect existing HaaF solution and reuse established conventions; independent configuration and releases.
2. Identity: local accounts, persistent UserId, login/logout, invitation-based account provisioning; ASP.NET Core Identity is the recommended implementation candidate. Founder requires invitation-only accounts. Proposed implementation: authorized administrator issues expiring, single-use invitations; enforce redemption server-side and reject uninvited registration. Protect page and backing endpoints server-side. Secure credential hashing, session management, CSRF protection, rate limiting and recovery appropriate to deployment.
3. Database: independent migrations; use HaaS domain model as reference, not a wholesale copy or replication. Distinguish User from Actor, native entities from external HaaS references, ownership from visibility and edit permissions. Support private/public records and provenance. Recommend private-by-default personal records pending founder confirmation. Enforce authorization on all reads/writes, including related entities and search. No cross-database access or migrations.
4. HaaS integration: inventory existing versioned API contracts and test temporal/geospatial retrieval, stable IDs, Event/Actor/Location relationships and pagination. All HaaS access through API; no HaaF-specific logic in HaaS. Preserve backward compatibility; substantial breaking changes require new API version. Use server-side credentials and bounded time/viewport queries where supported. If required contracts are absent, pull Andon and propose separate HaaS work; do not silently alter HaaS.
5. CesiumJS prototype: real Earth, camera controls, supported point/polygon/multiple-location rendering, time filtering, selection and performance measurements. No fabricated geography. Evaluate imagery/terrain licensing, attribution, delivery costs, mobile and WebGL fallback. No paid Cesium ion commitment. Keep visualization state independent of renderer.
6. Event exploration: selection opens preliminary Newspaper story with date, description, Actors and evidence where available; direct Newspaper navigation is a candidate.
7. Historical Trace: backward traversal of supported relationships, preserving direction and distinguishing causality from other associations; bounded progressive expansion, no invented links.
8. Application shell: deliver the Stage 2 historical exploration workspace after POC acceptance; exact styling and responsive behavior remain subject to review.
9. Operational foundation: configuration/secrets, logging without sensitive data, health checks, tests, independent deployment readiness and graceful handling of HaaS unavailability. No production deployment or spending implied.

## Original proposed acceptance gates (historical; Stage 1 closure decision above governs)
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
Founder-approved: project name, CesiumJS prototype, HaaS temporal geospatial API integration, login gate, invitation-only local HaaF accounts and independent HaaS-inspired database with ownership/visibility. Other work packages, implementation choices and acceptance details are proposed for review. Decompose into UCs after review; pull Andon on material ambiguity or missing contracts. Use fresh branches and PRs; no commits to closed/merged PR branches. Strategic product documents remain separate from operational project documentation. Related discovery: HaaF PRs #3 and #4 (recreated from HaaS PRs #626 and #627). This project does not modify those documents.
