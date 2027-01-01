# UC — Temporal Geographic Layers
Version 0.1 | 2027-01-01 | Draft / future discovery
UC identifier: pending allocation by Amanda. Product: Flo; architecture: Arch-Nemesis.

## Objective
Allow HaaF users to explore Earth as it existed at a selected historical date, where supported by evidence. Modern imagery must not be mistaken for historical geography. This is future work, not a Stage 1 or Stage 2 acceptance dependency.

## Primary use case
An authenticated explorer selects an Event or Place (e.g., Dresden in 1945). The globe retains the selected historical context and offers available date-appropriate layers. The user can compare periods, inspect sources, toggle layers independently and return to the present-day reference view.

## Candidate layers
- Historical imagery: georeferenced aerial photographs, satellite imagery and scanned maps.
- Political geography: time-valid boundaries, territories and jurisdictions, including disputed or uncertain boundaries.
- Physical geography: historical coastlines, rivers, lakes and other supported changes.
- Built environment: time-valid buildings, roads, settlements and infrastructure.
- Historical reconstructions: clearly differentiated from original observations and documentary evidence.

## Requirements
Distinguish Event date, selected visualization date, layer validity interval, imagery capture date and publication date. Preserve original date expressions and uncertainty. Support spatially partial coverage, approximate dates, conflicting sources and independent layer availability. Show source, license, attribution, geographic coverage, resolution and evidence/reconstruction status. Never silently substitute modern imagery as historical fact or invent missing historical geometry. If no appropriate layer exists, show a clearly labeled modern reference or no layer, with an explicit coverage warning. Allow comparison without implying that a reconstruction is an observation.

## Architecture discovery
Evaluate Cesium imagery, vector and 3D layer support, georeferencing, coordinate transformations, temporal indexing, tiled delivery, level of detail, caching, storage and licensing costs. Candidate layer metadata includes stable identifier, type, spatial extent, valid-from/to, capture date, uncertainty, provenance, license, revision and asset reference. Separate asset metadata from binary assets; ownership and storage architecture remain open. HaaS historical data is accessed exclusively through versioned APIs; no cross-database access. Determine whether authoritative temporal geographic metadata belongs in HaaS and how HaaF consumes it; do not introduce HaaF-specific logic into HaaS. No vendor, paid service, data migration or implementation approved.

## Proposed discovery sequence
1. Inventory legally usable historical datasets and evaluate coverage, accuracy and cost.
2. Prototype one bounded locality and two or more periods with documented sources; Dresden is a candidate, subject to asset availability.
3. Validate temporal selection, layer composition, fallback and attribution.
4. Evaluate scalable delivery and domain/API ownership before implementation approval.

## Proposed acceptance criteria
- Changing visualization date selects only compatible available layers, with uncertainty visible.
- Modern reference imagery is explicitly identified when historical coverage is absent.
- Independent layers can be toggled and compared while preserving Event selection.
- Every historical asset has traceable provenance, licensing and date/coverage metadata.
- Reconstructions and disputed geography are distinguishable from observed evidence.
- Missing or conflicting data, provider failures and incomplete spatial coverage are handled gracefully.
- Demonstrate bounded performance and document storage, delivery and licensing costs.
- Preserve existing application and API boundaries.

## Open decisions
UC numbering, delivery stage after Stage 2, data ownership, initial locality and datasets, temporal granularity, historical calendar handling, default fallback UX, licensing, cost limits and acceptance thresholds. Pull Andon if required evidence or contracts are unavailable. No implementation authorized by this draft.
