using System.Text.Json;

namespace HaaF.Web.HaaS;

public sealed record EventDateMapRow(
    Guid EventId,
    string Name,
    string TimeText,
    IReadOnlyList<EventDateMapLocation> Locations,
    string? Description = null,
    IReadOnlyList<EventDateMapTime>? Times = null);

public sealed record EventDateMapLocation(
    string GeoJson,
    string? LocationDescription,
    string? Context,
    string? Description,
    string? SpatialMeaning,
    double? UncertaintyRadiusMeters,
    Guid? EventLocationId,
    Guid? LocationId,
    Guid? TimeId,
    string? RelationshipType);

public sealed record EventDateMapTime(long Start, long End, string Text);

public sealed record HaaSLoginResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, string? Username);

public sealed record HaaSQueryResult(
    IReadOnlyList<EventDateMapRow> Events,
    HaaSResultState State,
    string? Message = null,
    int PayloadBytes = 0);

public enum HaaSResultState
{
    Success,
    Empty,
    Partial,
    ConfigurationError,
    AuthenticationError,
    Unavailable
}
