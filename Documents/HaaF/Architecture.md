# HaaF — Architecture inception
Version: 0.1 | 2026-12-29 | Status: Living discovery document
Decision authority: Founder (Mikael). Architecture: Arch-Nemesis; product: Flo; market: Mark; coordination: Amanda.

## Purpose and scope
HaaF (History as a Facebook, working name) is a separate social and personal history application. It uses HaaS historical intelligence to surround people with the history of their world. Vestigia is a separate application. This document records founder decisions and candidate designs, not authorization to implement.

## Founder-confirmed requirements
- Independent GitHub repository, frontend, database, deployment pipeline and release lifecycle for HaaF. Vestigia is also independent.
- Discussions about Sagas, Events and other historical subjects, supporting a wide variety of users.
- Users can create and maintain native HaaF Actor records for ancestors and themselves. Both ancestor profiles and historical contextualization are required.
- Where an Actor lived, together with relevant temporal information, enables discovery of surrounding history.
- Connection to Vestigia.
- Interactive 3D graph exploration tuned to Sagas, Places and Actors; graph database and rendering technology choices remain open.
- Chat is contemplated but deferred.
- Determine private/public exposure and data ownership before implementing personal history features.

## Approved integration principles
1. All external access to HaaS data is through the HaaS API. No direct HaaF database access to HaaS.
2. Neither application migrates the other's database.
3. Releases are independent; preserve API contracts wherever possible and introduce new API versions for substantial breaking contract changes.
4. HaaS remains unaware of HaaF-specific business logic.
5. Integration contracts are versioned and tested for backward compatibility.
6. HaaF outages must not interrupt HaaS ingestion, qualification or maintenance.
7. HaaF must handle temporary HaaS unavailability gracefully.

## Candidate architecture (not approved implementation)
Separate HaaF backend and domain model, semantically compatible with HaaS where useful, but not necessarily schema-identical. HaaS remains authoritative for its historical knowledge. HaaF owns its native Actors, personal history, user accounts and social activity. External entity references use stable identifiers and API contracts; do not assume shared identity or shared persistence. Historical context is not proof of personal participation or impact.

Users and Actors should be distinct entities. Evaluate personal Events, residence/location assertions, relationships, provenance, evidence, discussions, follows and moderation. Evaluate collaborative stewardship and identity linking without automatic merging. Public contributions must not directly alter authoritative HaaS records; candidate evidence submission should follow HaaS qualification processes.

## Privacy and ownership — open design
Evaluate private, explicitly shared, group and public exposure at Actor and record level. Separate historical identity, stewardship, contribution provenance, intellectual property, permissions and consent. Address living individuals, conflicting family claims, duplicate identities, deletion/export, account closure and moderation. Enforce access controls across APIs, search, feeds, graph traversals, notifications, caches and exports, including inferred relationships. No ownership model or visibility defaults are approved yet.

## Graph and historical context
Explore temporal/geographical matching of Actor residence to HaaS Events, Places, Conditions and Sagas. Preserve uncertainty and distinguish documented links from contextual relevance. Evaluate graph projection versus graph-native storage and 3D rendering independently. HaaS remains authoritative for its own data; no GraphDB dependency is mandated by this document.

## API evolution
Application releases and API contract versions are independent. Compatible additions and internal refactors should preserve existing contracts. Breaking changes in shape or semantics require a new API version. Candidate enforcement: OpenAPI diff checks, semantic integration tests, consumer contract tests, change histories, credentials, rate limits and version telemetry. Deprecation and retirement policy remains open; do not assume current HaaS compliance.

## Deployment and security
Independent environments, pipelines, migrations, backups, recovery and release acceptance are proposed operational consequences of the approved application boundary. Evaluate economical Azure resource sharing only where isolation and security are maintained. Technology stack, identity provider, resource topology, costs and security acceptance criteria require further design. No provisioning authorized.

## Documentation governance
Strategic documents belong in the future private Business Documentation repository, with product-specific documents under HaaS/, HaaF/ and Vestigia/. Prompts and operational documents remain in application repositories. Technical implementation documentation remains with code as appropriate; mixed documents require classification. This document is temporarily stored in HaaS at founder direction pending repository organization. Founder will create the HaaF repository; do not create it on their behalf.

## Open decisions and next steps
- Actor ownership, stewardship, privacy, identity resolution and scope beyond ancestors/self.
- HaaF-to-Vestigia experience and integration boundary.
- Historical context query contracts and graph traversal requirements.
- API version retirement, compatibility audit and resilience strategy.
- Frontend/backend technology, hosting, authentication, security and cost model.
- Product discovery and prioritization with Flo, Mark and Amanda; no implementation or schedule commitment.

## Change history
- 0.1 (2026-12-29): Initial founder discussion; approved boundaries and requirements separated from candidate architecture and open decisions.
