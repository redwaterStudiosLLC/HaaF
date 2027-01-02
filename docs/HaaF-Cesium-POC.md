# HaaF CesiumJS POC

## Contract inventory

- HaaF and HaaS use separate SQL databases and credentials. HaaF has no HaaS database connection or migration reference.
- The HaaS candidate is `GET /api/events/date-map?from={value}&through={value}&hemisphere={value}`.
- Authentication is JWT bearer; local OpenAPI verified `POST /api/auth/login` and `GET /api/events/date-map`. Login returns an `AccessToken` and expiry. The read-only account's authorization scope still requires confirmation.
- The source DTO names are `EventDateMapRow`, `EventDateMapLocation` and `EventDateMapTime`. GeoJSON is a string and must be parsed and validated.
- The POC accepts explicit `yyyy-MM-dd` date inputs only, caps ranges at 366 days, and caps responses at 500 Events and 2 MB.
- HaaS access is limited at the shared client boundary to 20 requests/minute and 3 concurrent requests.
- Point, MultiPoint, Polygon (including holes) and MultiPolygon geometry are supported; unsupported or missing geometry is reported, never fabricated.

## Local SQL Server setup

Create an isolated HaaF database. Never use the HaaS database or HaaS credentials.

Configure through environment variables or user secrets:

- `ConnectionStrings__HaaFDatabase`
- `HAAF_BOOTSTRAP_ADMIN_USERNAME`
- `HAAF_BOOTSTRAP_ADMIN_EMAIL`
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

Set the bootstrap administrator username, email and password only for local provisioning. Bootstrap creates a new admin only; it never elevates an existing ordinary account. All role-creation and assignment failures are checked. Restart the application, then remove or rotate the password environment value.

Open `/admin` as the Administrator, enter an invitee email, and copy the returned token and 72-hour expiry. The founder may deliver these values manually; never paste them into logs or source control.

The invitee opens `/redeem`, supplies matching email, username, password and token. Reuse and expiration are rejected server-side.

The application exposes no public registration route. Page and data endpoints require authenticated HaaF users.

## HaaS service credential

Configure `HaaS:Username=haaf-readonly` and its password using user secrets or environment variables. HaaF posts credentials to `POST /api/auth/login`, caches the returned JWT in server memory until shortly before expiry, and sends it only as a bearer header to `GET /api/events/date-map`. If a cached JWT receives 401, HaaF reacquires a token and retries once; static bearer-token configuration is not refreshed. The configured timeout bounds gate acquisition, authentication, response headers/body reads, and retries.

The endpoint returns 401 without authentication and the login route is available. Verify the account's least-privilege authorization scope before operational acceptance; do not use a privileged administrator account or any human credentials.

## Cesium assets and imagery

- CesiumJS: pinned to `1.135.0`, loaded from an exact unpkg URL.
- Terrain: ellipsoid terrain only; no Cesium ion terrain or world assets.
- Imagery: Esri World Imagery global satellite tiles, with visible attribution. No terrain, 3D buildings, or ion assets are enabled.
- Licensing: Apache-2.0 applies to CesiumJS. Esri imagery is served by ArcGIS Online; confirm the provider's current usage terms, attribution requirements, and suitability before external/public deployment.
- Individual Event markers display a short 3–7-word teaser anchored to the marker. Cesium's built-in label clustering replaces overlapping teasers with distinct Event counts until zoom separates them; marker points remain visible.
- Clicking a cluster cycles through its Events, including Events at identical coordinates. The selected Event's highlighted marker and teaser remain visible until another Event is selected; full title and description remain in the details panel.
- No Cesium ion access token is configured.

This POC is not a production license, content, or deployment approval.

## Live-data smoke test

With an authorized HaaS service credential:

1. Sign in to HaaF and open `/earth`.
2. Query two valid 30-day modern ranges and verify Event counts and source IDs differ where data permits.
3. Select multiple Events and compare the detail panel to the source response.
4. Verify Point, Polygon, MultiPoint and MultiPolygon behavior from actual GeoJSON.
5. Verify individual markers show short 3–7-word teasers, overlapping teasers are replaced by distinct Event counts, and counts separate as the camera zooms in while marker points remain visible.
6. Select a marker and verify its highlighted marker and teaser remain visible until another Event is selected; verify the details panel retains the full title and description. Repeatedly click a cluster to reach every Event, including Events with identical coordinates.
7. Verify missing and unsupported geometry are reported rather than invented.
8. Repeat with an invalid credential and with the HaaS endpoint stopped; confirm authentication, unavailable and outage states are distinct.
9. Check stale-request cancellation by changing the range during a slow response.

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

## Validation completed in this development environment

- `dotnet test HaaF.sln --nologo`: 27 tests passed, including isolated relational Identity/invitation tests, concurrent invitation redemption, HTTP/static-asset boundaries, stalled-body timeout, JWT refresh, and deadline-edge retry regression coverage.
- HaaS OpenAPI and health endpoint were reachable at the configured local URL; unauthenticated date-map access returned 401.
- Authenticated HaaF-to-HaaS smoke test for 2026-12-01 through 2026-12-31 returned 72 Events and 57 Locations. The temporary HaaF SQL database was migrated for the test and dropped afterward.
- Microsoft Edge headless rendered the HaaF login route. Automated HTTP smoke tests separately verify that the authenticated Earth route renders the Cesium host and the Cesium JS module is served.

## Remaining acceptance checks

- Confirm the `haaf-readonly` account is authorized only for the intended HaaS read endpoint.
- Run the live Event/date/geography smoke test with a second date window and inspect source IDs and geometry interactively.
- Confirm final imagery tile-host usage policy before any external/public deployment.
- Run interactive globe selection/geometry checks and record desktop/mobile performance baselines.
