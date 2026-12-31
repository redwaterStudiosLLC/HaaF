# HaaF CesiumJS POC

## Contract inventory

- HaaF and HaaS use separate SQL databases and credentials. HaaF has no HaaS database connection or migration reference.
- The HaaS candidate is `GET /api/events/date-map?from={value}&through={value}&hemisphere={value}`.
- Authentication is JWT bearer authentication in the HaaS source; runtime login, least-privilege service identity, token lifetime and deployed contract remain unverified.
- The source DTO names are `EventDateMapRow`, `EventDateMapLocation` and `EventDateMapTime`. GeoJSON is a string and must be parsed and validated.
- The POC caps modern ISO ranges at 366 days and response data at 500 Events and 2 MB.
- Unsupported GeoJSON types and missing geometry are not rendered or fabricated.

## Local SQL Server setup

Create an isolated HaaF database. Never use the HaaS database or HaaS credentials.

Configure through environment variables or user secrets:

- `ConnectionStrings__HaaFDatabase`
- `HAAF_BOOTSTRAP_ADMIN_USERNAME`
- `HAAF_BOOTSTRAP_ADMIN_PASSWORD`
- `HaaS__BaseUrl`
- `HaaS__BearerToken` for a pre-issued token, or both `HaaS__Username` and `HaaS__Password` for server-side JWT login
- `HaaS__TimeoutSeconds` (default 20)
- `HaaS__MaxEvents` (default 500)
- `HaaS__MaxResponseBytes` (default 2000000)

The last HaaS credential and both bootstrap values are secrets and must not be stored in git or `appsettings.json`.

Create/update the database migration:

```powershell
dotnet ef database update --project src/HaaF.Web/HaaF.Web.csproj --startup-project src/HaaF.Web/HaaF.Web.csproj --context HaaFDbContext
```

## Bootstrap and invitations

Set the bootstrap administrator variables only for the local provisioning process, restart the application, and then remove or rotate the password environment value.

Open `/admin` as the Administrator, enter an invitee email, and copy the returned token and 72-hour expiry. The founder may deliver these values manually; never paste them into logs or source control.

The invitee opens `/redeem`, supplies matching email, username, password and token. Reuse and expiration are rejected server-side.

The application exposes no public registration route. Page and data endpoints require authenticated HaaF users.

## HaaS service credential

Configure a read-only, least-privileged HaaS service identity. The credential must be able to read `GET /api/events/date-map` only if that route is part of the target's authorization policy.

Do not use a privileged administrator account or human credentials. The runtime login endpoint, deployed OpenAPI and token issuance contract are live blockers until separately confirmed.

## Cesium assets and imagery

- CesiumJS: pinned to `1.135.0`, loaded from an exact unpkg URL.
- Terrain: ellipsoid terrain only; no Cesium ion terrain or world assets.
- Imagery: OpenStreetMap tile imagery, with visible attribution.
- Licensing: Apache-2.0 applies to CesiumJS; OSM data is ODbL and tile usage is subject to the provider usage policy. Confirm the final tile host and attribution before external deployment.
- No Cesium ion access token is configured.

This POC is not a production license, content, or deployment approval.

## Live-data smoke test

With an authorized HaaS service credential:

1. Sign in to HaaF and open `/earth`.
2. Query two valid 30-day modern ranges and verify Event counts and source IDs differ where data permits.
3. Select multiple Events and compare the detail panel to the source response.
4. Verify Point, Polygon, MultiPoint and MultiPolygon behavior from actual GeoJSON.
5. Verify missing and unsupported geometry are reported rather than invented.
6. Repeat with an invalid credential and with the HaaS endpoint stopped; confirm authentication, unavailable and outage states are distinct.
7. Check stale-request cancellation by changing the range during a slow response.

Do not replace live verification with fixture tests.

## Repeatable baseline

Record the following for desktop and mobile:

- Initial page load time
- HaaS API latency
- Event count and Location count
- JSON payload bytes
- Imagery request count and transferred bytes
- Time to first Earth render
- Entity refresh time
- Approximate browser memory before and after repeated range changes
- WebGL availability and fallback behavior
- Browser and device information

## Remaining live blockers

- Deployed HaaS base URL/OpenAPI availability
- Confirmed least-privilege JWT bearer credential and issuance method
- Runtime response shape verification
- Live Event/date/geography acceptance smoke test
- Confirmation of exact imagery production usage policy
