# HaaF Foundation - Stage 2A FUNdamental Acceptance

**Verification date:** 2027-01-01 UTC

## Scope

Stage 2A establishes the dark historical exploration workspace while preserving the accepted Stage 1 globe and HaaS date-map integration. It does not add fabricated Saga, Actor, or Place data.

## Implementation

- Persistent left product navigation with Earth as the active destination.
- Dominant central Cesium globe retained with Event clustering and teaser labels.
- Compact floating selected-Event panel over the globe.
- Right discovery column with Sagas, Actors, and Places in that order.
- Independent search controls and loading, empty, and unavailable states for all discovery panels.
- Cesium `moveStart`/debounced `moveEnd` notification mechanism for settled-camera discovery context.
- Context generations guard against stale contextual updates.

## API and contract status

The existing HaaS integration exposes only the date-map Event endpoint. Verified contracts do not include Sagas, Actors, Places, or contextual discovery search. Discovery panels therefore report unavailable rather than inventing endpoints or historical relationships.

## Acceptance status

- Application shell: implemented.
- Globe preservation: implemented on the existing Stage 1 renderer path.
- Floating Event details: implemented.
- Three discovery panels: implemented.
- Independent search controls and states: implemented; no result-producing contract is represented.
- Settled-camera notification: implemented with movement coalescing and stale-context generations.
- HaaS-only integration: preserved; no HaaS or HaaF database contract was added.

## Missing Stage 2B contracts

Before discovery queries can be implemented, separate HaaS API contracts are required for:

1. Saga search/results relevant to an era and geographic context.
2. Actor search/results associated with displayed Events.
3. Place search/results derived from Event to Location to Place relationships.
4. Viewport and settled-camera semantics, if those results are expected to filter geographically.
5. Pagination, stable IDs, result limits, and empty/unavailable response semantics.

These contracts are not assumed or mocked in HaaF.

## Verification

Run:

```powershell
dotnet test tests\HaaF.Tests\HaaF.Tests.csproj --no-restore --nologo
```
