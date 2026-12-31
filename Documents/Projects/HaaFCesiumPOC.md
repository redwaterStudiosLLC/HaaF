# HaaF Foundation — CesiumJS Proof of Concept
Version 0.1 | 2026-12-30 | Proposed implementation specification
Parent: [HaaF Foundation](HaaFFoundation.md)
Owner: Mikael; coordination: Amanda; architecture: Arch-Nemesis; implementation: Codex.

## Objective
Demonstrate a navigable historical Earth using CesiumJS and real HaaS temporal geospatial data from the first working iteration. Validate the experience, API feasibility, rendering fidelity, performance and licensing before committing to a production visualization architecture.

## Founder decisions
- Use CesiumJS; connect to live HaaS data from day one, not a mock-data-first milestone.
- Invitation-only local HaaF accounts; protect the globe and backing endpoints.
- HaaS integration exclusively through versioned APIs. No cross-database connections, shared migrations or HaaF-specific logic in HaaS.
- No mandatory Cesium ion dependency or paid subscription. Target incremental licensing cost: $0; hosting and bandwidth are separate.

## Proposed scope
- Interactive 3D Earth with pan, rotation, zoom and camera navigation.
- Freely licensed base imagery (NASA Blue Marble is a candidate); verify exact asset rights, attribution, resolution and delivery terms before adoption. Use an explicit imagery provider and disable implicit ion-dependent defaults.
- Retrieve real Events, associated Locations and temporal metadata through HaaF server-side integration. Preserve stable IDs, original temporal expressions and geometry provenance.
- Display supported point, polygon and multiple-location representations without inventing coordinates or reducing ambiguous geography to a falsely precise point. Report unsupported/missing geometry separately.
- Provide a date/range selector, refresh results when the range changes, and display selected Event title, date and available description. Selection is the future Newspaper entry point.
- Preserve temporal uncertainty and BCE dates where supported; do not silently coerce ambiguous dates or unsupported calendar expressions.
- Show loading, empty, partial-result and service-unavailable states. Keep camera navigation usable during HaaS outages.

## Proposed architecture
Browser (CesiumJS renderer) -> authenticated HaaF endpoint -> HaaF API client -> versioned HaaS API.
Imagery is a separately configured, licensed resource. HaaF owns its local identity and database; HaaS owns its historical data. No replication or persistent historical cache is required for this POC.
Keep HaaS credentials server-side, use least privilege and HTTPS outside local development. Never expose credentials in client bundles, URLs or logs. Pin CesiumJS version and track dependencies. Reuse existing HaaF conventions; avoid a new framework solely for the globe.

## Implementation sequence
1. Inspect HaaF foundation status and actual HaaS OpenAPI contracts. Identify authentication, event/location DTOs, temporal query semantics, pagination, geometry coordinate reference system and query limits. Record verified endpoints; do not invent contracts.
2. Verify invitation-only authentication and server-side authorization prerequisites. If missing, implement or coordinate the foundation dependency before exposing live data.
3. Select and document imagery source and licensing; build the CesiumJS shell without requiring ion credentials.
4. Implement bounded live API retrieval and renderer adapter in the same POC increment. Use viewport/date filters where supported, pagination, cancellation of stale requests, timeouts and bounded retries. Avoid unbounded full-corpus requests. If required API capabilities are missing, pull Andon and propose separate HaaS work.
5. Implement temporal filtering, geometry rendering, event selection and error states. Test against live HaaS data; fixtures are allowed for automated tests only, not as a substitute for live acceptance.
6. Measure and document initial load, API latency, event/geometry counts, rendering responsiveness, browser memory, payload size and imagery traffic. Record desktop and mobile/WebGL limitations. Recommend next steps based on measurements.

## Acceptance criteria
- Authorized invited user can navigate the globe; unauthorized page and data requests are rejected.
- At least one real HaaS Event is displayed using its actual associated geography, with verified source ID and date; demonstrate multiple events and date-range changes.
- Supported geometry types and multi-location events render correctly; unsupported or absent geometry is explicitly accounted for. No fabricated locations or dates.
- Selecting an Event displays available details tied to the correct source ID.
- HaaS outages and empty results are distinguishable; no uncontrolled retry loops or cross-service failure propagation.
- No direct HaaS database access, browser-exposed HaaS credentials or mandatory ion service calls.
- Automated build/tests pass; manual live-data smoke test, licensing/attribution review and performance baseline recorded. Merge alone is not operational acceptance.
- Document observed limitations and any unresolved API gaps; no production readiness claim.

## Deferred
Full Newspaper rendering, causal graph and Historical Trace, historical borders, advanced clustering/caching, private ancestor editing, photorealistic terrain/buildings, production deployment and customer research. These remain governed by the parent project.

## Cost and governance
CesiumJS is Apache-2.0 licensed; confirm the selected version and third-party notices. Base imagery licensing must be verified separately. Estimate hosting/egress from measured usage before production. No paid service commitment without founder approval.
This is a proposed POC specification, not authorization to modify HaaS or deploy production. Codex should pull Andon for missing contracts, security prerequisites, licensing uncertainty or material scope changes. Use a fresh branch and PR for implementation; do not commit to merged/closed PR branches.
