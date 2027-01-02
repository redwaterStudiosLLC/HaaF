# UC — Contextual Discovery
Version 0.1 | 2027-01-01 | Stage 2 — FUNdamental
Status: Founder-approved camera refresh behavior; remaining design details proposed. UC number pending allocation.

## Objective
Preserve the dominant globe while presenting three stacked, independently searchable discovery panels on the right: Sagas, Actors, Places.

## Context
Use the selected historical date range, settled camera viewport, displayed Event set and selected Event identity. Define displayed Events by the active globe result set, not individual cluster markers.

- Sagas: relevant to the displayed era; use geographic context and documented Event associations to refine relevance.
- Actors: associated with displayed Events.
- Places: derive from displayed Events through Event → Location → Place relationships; do not assume a direct Event–Place link or invent geography.
- Each panel supports independent search; broader search and ranking behavior remain proposed.

## Founder decision — automatic refresh
Rotating or zooming the globe automatically refreshes all three panels after the camera settles. Do not continuously query while the camera is moving. Date range changes refresh the Event set and dependent panels. Hover displays compact floating Event details without triggering discovery refresh. Explicit Event selection updates selection context.

## Implementation guardrails
Use Cesium camera moveEnd or equivalent settled-camera signal, coalescing duplicate notifications. Exact debounce interval is an implementation choice. Cancel superseded requests where possible and reject stale responses by context generation. Preserve search text and valid selections; do not silently present old results as current. Deduplicate by stable HaaS IDs. Prefer bounded batched API reads, not per-Event request fan-out. Keep globe interaction responsive and distinguish loading, empty and unavailable results. HaaF accesses HaaS exclusively through versioned APIs; verify contracts before implementation and pull Andon if missing. No direct cross-database access.

## Acceptance
- Rotate and zoom: no continuous discovery queries during movement; all three panels refresh against the final settled context.
- Rapid consecutive movements and date changes cannot allow older results to overwrite newer context.
- Saga results respect the active era; Actor results reflect displayed Event associations; Place results follow supported Location relationships.
- Empty Event results do not leave stale Actor or Place suggestions.
- Hover does not trigger discovery requests; explicit selection updates context.
- Independent search text survives contextual refresh.
- Globe remains usable during loading and failures; missing associations are not fabricated.

## Dependencies and exclusions
Verify existing HaaS API support, viewport semantics and handling of clusters, antimeridian and missing geography. Exact ranking, result limits and broader search semantics require design review. Floating detail layout and chronological versus relationship traversal belong to separate UCs; traversal semantics remain undecided. Production performance testing and imagery licensing are separate follow-ups. No implementation or spending authorized.
