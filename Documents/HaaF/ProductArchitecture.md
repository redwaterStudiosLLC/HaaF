# HaaF — Product Architecture
Version: 0.4 | 2026-12-29 | Status: Product discovery
Decision authority: Mikael (founder). Product: Flo; market: Mark; architecture: Arch-Nemesis; coordination: Amanda.

## Vision
HaaF connects contemporary developments, historical discovery, personal history and community. Every headline has a history. Working positioning: Today's news. Thousands of years in the making. These are candidate taglines, not approved branding.

HaaF is intended to be free, with participation helping improve HaaS and providing an organic discovery channel for Vestigia. HaaF and Vestigia are independent applications. See HaaF architecture inception PR #626 for integration boundaries.

## Founder direction
- Provide a Newspaper presenting recent events and enabling users to trace them backward through historical Events and Actors as far as supported by evidence.
- Place newspaper items on a map as well.
- Enable discussions about historical entities and subjects.
- Let users create and maintain Actors for themselves and ancestors and discover the historical world surrounding them.
- Provide 3D graph exploration tuned to Sagas, Places and Actors.
- Connect to Vestigia; chat remains contemplated, not committed.

## Candidate landing experience
Make the Newspaper the prominent entry point, potentially the default homepage. Anonymous visitors should be able to discover meaningful history without registration. Proposed navigation: Newspaper/Home, Explore, My World, Community. Search across historical entities. Offer recent developments, Today in History, featured Sagas and Places, and an accessible ancestor discovery entry point. Returning users may receive a personalized edition. Exact homepage hierarchy, navigation and registration gates remain open.

## Newspaper
A daily discovery experience rather than a conventional breaking-news competitor. Each story anchors to one or more historical entities and offers source context, historical exploration, geographic exploration and discussion. Distinguish current events from historical anniversaries and newly added historical records. Do not present stale information as current. Show event dates, publication/update dates and relevant evidence.

Candidate editorial models: recent verified HaaS Events; externally sourced current news linked to HaaS; or hybrid. Flo recommends evaluating HaaS-first to minimize editorial and integration complexity. Publication cadence, selection criteria, coverage, sourcing/licensing, qualification thresholds and freshness expectations remain open. Existing current-event intake lag may affect timeliness; do not promise real-time reporting.

## Four perspectives of one historical fabric
| Perspective | User question |
| --- | --- |
| Newspaper | What happened? |
| Map | Where did it happen? |
| Timeline | When did it happen? |
| Graph | How is it connected? |

Candidate interaction model: selection of an Event, Actor, Place or Saga preserves exploration context across perspectives. Newspaper items with supported geography appear on the map; selection opens the corresponding story and vice versa. As users explore historical predecessors or related entities, the map and timeline evolve with the selected historical context. Users can branch into Actors, Places, Conditions, Sagas and other Events, and return to their starting story. Evaluate breadcrumbs, filters, time controls and progressive graph expansion. No fixed layout or synchronization implementation is approved.

### Illustrative journey
A story about the Panama Canal leads to the 2016 expansion, 1999 transfer of control, 1977 treaties, 1914 opening, 1903 independence of Panama and earlier French construction. An Actor connection through Ferdinand de Lesseps may lead to the Suez Canal. This is an illustrative exploration path, not verified HaaS records or a claim that every adjacent item is causally connected.

## Geographic and historical integrity
Use HaaS Place/Location semantics through the API. Support points, polygons and multiple locations where supported. Historical boundaries must be time-appropriate; distinguish missing, uncertain and approximate geography. Never fabricate coordinates or use a modern boundary as historical fact. Distinguish documented causal edges from chronological, contextual and other associations; display evidence and uncertainty. Traversal depth is limited by available evidence, not an invented complete chain. Evaluate map loading and caching to control costs; permanent map, expandable map or separate synchronized view remains open. Do not assume HaaS admin map-loading policy automatically applies to the consumer UX.

## Historical entity destinations
Candidate entity pages for Actors, Events, Places, Sagas and potentially Conditions: overview, timeline, graph, geography, sources and discussions as applicable. Follow/save entities and navigate relationships. Distinguish HaaS authoritative content from user contributions and opinions.

## My World and personal history
Users can create native HaaF Actors for themselves and ancestors. Explore their surrounding history using residence/location and time information, without implying participation. Candidate personalized newspaper sections include followed Places, Actors, Sagas, subjects, family context, new historical information and discussion activity. Privacy, consent, stewardship, ownership, identity linking, moderation and visibility must be designed before exposure of personal information. No automatic public sharing or identity merging is approved.

## Community and commercial experience
Candidate engagement loops: daily edition, historical anniversaries, entity updates, personal discoveries and persistent entity discussions. Avoid dependence on an existing social network for initial usefulness. Vestigia discovery should arise naturally from relevant journeys; exact integration and commercial presentation remain open. Audience hypotheses include history enthusiasts, genealogists, local historians, researchers, students and curious readers. Validate rather than assume demand.

## Application boundary
All HaaS data access through versioned HaaS APIs; independent database, repository and releases. HaaF-specific presentation, personalization and social logic belong in HaaF. No direct cross-database access or migrations. HaaF outages must not disrupt HaaS; graceful degradation during HaaS unavailability is required. No technology selection or implementation authorization follows from this document.

## Historical Trace — discovery concept
Founder preference: explore a 3D Earth globe rather than the existing flat map. Selecting a Newspaper Event anchors the globe at its supported geography and opens its date, description, Actors and Sagas. Candidate Trace History action progressively reveals earlier related Events, rotating or zooming the Earth as appropriate. Offer stepwise traversal, time slider, backward and forward exploration, branching by causal links, Actors, Places and Sagas, and return to the origin. Preserve selection and exploration history. Explore vertical time as an optional spatial dimension to separate Events sharing geography across centuries; not a mandatory design.

## Geographic-to-Graph Transformation — discovery concept
Founder endorsed capturing the idea of transitioning from an Earth-based news view to a GraphDB-style mesh of historical Events and Actors. Explore a continuous reversible morph: geographic anchors on Earth gradually become relationship-layout nodes as the globe fades; retain the selected entity, expanded relationships, time window and navigation history. A slider or discrete view controls are alternatives; allow independent time controls. The mesh may include Events, Actors, Places, Sagas and Conditions, with progressive expansion and filters to avoid clutter. Selecting an Actor or Event in the mesh can return the user to its geographic context where supported. Entities without known geography remain explorable in the mesh without fabricated coordinates. Geography, time and relationships are independent dimensions of the same historical fabric.

Candidate visual language: blue origin, gold earlier Events, purple Actors, teal Sagas; solid causal edges, dashed noncausal associations, shaded polygon geometry and explicit uncertainty indicators. These are exploratory conventions, not approved branding or accessibility specifications. Relationship lines are not physical travel routes; preserve edge direction and distinguish causality from backward traversal. Illustrative mockups are not verified HaaS data. Evaluate animated transitions, reduced-motion alternatives, accessibility, graph readability and performance. Graph rendering, graph projection and graph-native persistence are separate decisions; no GraphDB or globe library selected.

## Deferred caching consideration
Founder identified HaaF as a candidate for caching, explicitly deferred until later. Explore shared newspaper editions, revision-aware historical entities and geometry, reusable graph projections and privacy-isolated personalized views. HaaS remains authoritative; caches are disposable and rebuildable, populated through versioned APIs only. Evaluate freshness, invalidation, corrections, privacy, API compatibility and graceful degradation. No caching technology or implementation approved.

## Homepage layout and historical discussion
Founder direction: Newspaper is the central entry to open-ended backward exploration of Events and Actors, limited by available evidence. Desktop concept includes left navigation for deeper exploration and featured interesting Sagas in the upper-right. Candidate navigation: Newspaper, Earth, Explore, Sagas, Actors, Places, My World, Community, Saved; responsive layout, search, featured selection and exact navigation remain open. Profiled users must be able to comment on history. Prefer persistent entity-level discussions accessible from Newspaper, Earth, graph and entity pages; article-specific discussion is an open option. Anonymous reading, registered commenting/replies/following/saving, and evidence contribution are candidate participation levels, not approved security roles.

## Community contribution feedback loop and attribution
Founder requirements: comments are owned and stored by HaaF with the author's HaaF UserId; HaaS must be able to query them for entity improvements. Preserve independent application boundaries; propose an authorized versioned HaaF contribution API, not direct database access, with a generic consumer contract to avoid coupling HaaS to social internals. Candidate fields: CommentId, UserId, entity origin/type/id, content, creation/modification timestamps, parent comment, visibility and moderation status. Distinguish native HaaF entities from HaaS references. Evaluate permission-filtered retrieval, incremental processing, deduplication, moderation and provenance. Comments are leads, not historical facts; qualification and evidence review precede authoritative updates. Potential improvements include missing Events, Actors, dates, Locations, relationships, sources, descriptions and causal edges.

Founder requires durable, accurate contributor credit for historical improvements originating through HaaF, particularly Events. Extend the concept to other entities where appropriate. Distinguish source/reference (supports assertion), contributor (who supplied information), contribution (what was supplied), qualification (evaluation), and Entity Journal (actual change). Explore change-level attribution linked to accepted contributions, stable identifiers and multiple contributors, rather than crediting an entire entity indiscriminately. Candidate UX: community contributors on entity pages, profile links subject to consent, contribution history and counts, and acceptance notifications. Preserve evidence and provenance under applicable permissions; pseudonymous/anonymous public credit, account deletion, privacy, correction/reversal and retention rules remain open. Never treat user identity as evidence or reward unverified claims.

## Historical Achievements and Collections
Founder endorses collectible awards inspired by Untappd, expanding across tasks and activities in HaaF and completion of historical orienteering paths in Vestigia. Discovery should be enjoyable in itself, including for users who never contribute evidence. Candidate categories: exploration, participation, verified contribution, personal/family history, historical learning, and physical historical orienteering. Explore collectible medallions, multi-level awards, themed collections, progress indicators, profile showcases, notifications, limited-time historical challenges and unique path-specific souvenirs. Examples (illustrative only; names and thresholds not approved):
- Time Traveler (10 centuries), World Explorer (25 countries), First Discovery (first Historical Trace), Roman Scholar (50 Roman Events, progressive levels), Saga Explorer (10 Sagas), Family Historian (ancestor exploration).
- History Maker (first accepted contribution), Archivist (10 accepted sources), Connection Maker (accepted missing relationship), Community Historian (valuable participation).
- Vestigia: First Expedition (first completed path), Medieval Wanderer (five medieval paths), Stockholm Explorer (city collection), Across Borders (five countries), Time Walker (sites across ten centuries), Saga Walker (related locations), Grand Expedition (multiday journey).
- Additional collections by civilization, country, century, scientific discovery, historical personality, Saga, or seasonal theme; exploring every Roman emperor is another candidate challenge.

Reward meaningful exploration and quality rather than raw clicks, comment volume or spam. Candidate award records associate stable UserId, versioned criteria, award time and qualifying activity/evidence; evaluate anti-abuse, idempotency, revocation/correction, accessibility, privacy and verified completion. Contribution awards depend on confirmed HaaS improvements; HaaS remains unaware of gamification. Vestigia journeys can be discovered through relevant HaaF Sagas and completed achievements may appear in a historical profile, creating organic cross-product discovery. Independent applications remain required. Cross-product identity and achievement ownership are undecided: separate application-owned awards aggregated for display, HaaF-owned awards with verified Vestigia activity reporting, or shared RWS identity/achievement service. Defer shared infrastructure decisions until identity requirements are understood. No award catalog, thresholds, monetization, technology or implementation is approved.

## Revised landing direction and reusable Earth canvas
Founder direction (supersedes earlier candidate Newspaper-first hierarchy): experience-first, spinnable Earth globe initially displays recent news Events; selecting any Event opens its Newspaper story. The same globe can render Sagas, a year in humanity and other historical queries. CesiumJS is the Foundation prototype choice. Explore a renderer-independent query result and selection model, temporal playback, Actor/Place/ancestor/subject queries and direct Newspaper access. These additional interaction details are candidates, not implementation commitments. Validate customer behavior after initial release.

## Visual credibility and community approachability
Founder-approved design direction: HaaF is a serious historical effort, not a flashy entertainment interface. Inspire curiosity through the richness of human history rather than visual spectacle. Favor natural Earth imagery, restrained colors, clean typography, meaningful markers, purposeful user-controlled motion, historical significance and accessible sources, dates, uncertainty and documented relationships. Avoid excessive glow, theatrical transitions and science-fiction styling. Keep awards discreet, primarily in profiles. Historical atlas, museum exhibition and National Geographic are illustrative visual benchmarks, not branding or asset licenses.

Founder raises a participation risk: an overly polished, authoritative presentation may discourage comments. Explore complementary historical canvas (credible, evidence-based) and community experience (welcoming, conversational). Candidate interaction: prominent contextual discussion entry, approachable prompts such as Ask a question, Share a thought, Suggest a source; threaded replies, appreciation and optional community activity feed. Welcome ordinary questions and personal connections as well as scholarly contributions. Distinguish community opinion from authoritative history; no automatic promotion of comments into facts. Validate participation and moderation design after launch. These social UX details remain discovery proposals.

## User-to-user communication
Founder requires users to be able to communicate with other users, beyond comments on historical entities. Explore user profiles, following users and historical entities, comments and threaded replies, mentions, direct/private messaging, interest groups, sharing historical discoveries and collaborative research. These individual mechanisms are discovery candidates; messaging scope and rollout order remain undecided. Prefer establishing basic community interaction before implementing private messaging. HaaF exclusively owns social relationships, messages and activity. Private communications must never be exposed to HaaS contribution intake. Design blocking, reporting, moderation, consent, notification preferences and privacy controls before exposing social features. Preserve the distinction between community interaction and qualified historical contributions.

## Next discovery decisions
- Newspaper editorial model, freshness, selection and sources.
- Anonymous versus registered landing experience and personalized edition.
- Map placement, temporal navigation and synchronized perspective interaction.
- Historical traversal semantics, evidence presentation and graph usability.
- Personal Actor ownership/privacy and community moderation.
- Vestigia integration and product validation measures.

## Governance
Strategic product architecture belongs in the future Business Documentation repository under HaaF/. This is a temporary HaaF repository location pending business documentation organization. Operational prompts and technical implementation documents remain with the relevant application. No repository creation, migration, implementation or spending is authorized by this document.

## Change history
- 0.1 (2026-12-29): Capture founder direction for Newspaper, historical traversal and map, with candidate homepage, personalization, entity pages and four-perspective UX.
- 0.2 (2026-12-29): Capture Historical Trace, globe preference, reversible geographic-to-graph transformation, optional spatial time and deferred caching.
- 0.3 (2026-12-29): Capture homepage layout, profiled-user discussions, HaaF-owned comments, HaaS contribution feedback and attribution, and cross-product historical achievements including Vestigia orienteering.

- 0.4 (2026-12-30): Capture experience-first query-driven Earth, restrained visual direction and community participation concern with candidate social UX.
