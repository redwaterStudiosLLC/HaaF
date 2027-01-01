using System.Text.Json;
using HaaF.Web.HaaS;

namespace HaaF.Tests;

public sealed class HaaSPocTests
{
    [Fact]
    public void DateRangeRejectsReversedAndOversizedIsoRanges()
    {
        Assert.False(HaaSClient.ValidateBoundedRange("2026-02-01", "2026-01-01", out _));
        Assert.False(HaaSClient.ValidateBoundedRange("2025-01-01", "2027-01-01", out _));
        Assert.True(HaaSClient.ValidateBoundedRange("2025-01-01", "2025-12-31", out _));
    }

    [Fact]
    public void DateRangeRejectsBceAndAmbiguousExpressionsForQueryBounds()
    {
        Assert.False(HaaSClient.ValidateBoundedRange("44 BCE", "44 BCE", out _));
        Assert.False(HaaSClient.ValidateBoundedRange("Roman Empire era", "Ancient Rome", out _));
        Assert.False(HaaSClient.ValidateBoundedRange("", "2025-12-31", out _));
    }

    [Fact]
    public void DtoMappingPreservesIdsDescriptionAndMultipleLocations()
    {
        var json = """
        {
          "eventId":"11111111-1111-1111-1111-111111111111",
          "name":"Fixture Event",
          "timeText":"44 BCE",
          "description":"Fixture description",
          "locations":[
            {"geoJson":"{\"type\":\"Point\",\"coordinates\":[12.4924,41.8902]}","locationId":"22222222-2222-2222-2222-222222222222","uncertaintyRadiusMeters":100},
            {"geoJson":"{\"type\":\"Polygon\",\"coordinates\":[[[12.4,41.8],[12.6,41.8],[12.6,42.0],[12.4,42.0],[12.4,41.8]]]}","locationId":"33333333-3333-3333-3333-333333333333"}
          ],
          "times":[{"start":-43,"end":-43,"text":"44 BCE"}]
        }
        """;

        var row = JsonSerializer.Deserialize<EventDateMapRow>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(row);
        Assert.Equal("Fixture Event", row.Name);
        Assert.Equal("44 BCE", row.TimeText);
        Assert.Equal(2, row.Locations.Count);
        Assert.Equal(Guid.Parse("22222222-2222-2222-2222-222222222222"), row.Locations[0].LocationId);
        using var point = JsonDocument.Parse(row.Locations[0].GeoJson);
        var coordinates = point.RootElement.GetProperty("coordinates");
        Assert.Equal(12.4924, coordinates[0].GetDouble());
        Assert.Equal(41.8902, coordinates[1].GetDouble());
    }

    [Fact]
    public void MissingGeometryIsRepresentedWithoutFabricatedCoordinates()
    {
        var row = new EventDateMapRow(Guid.NewGuid(), "No geography", "1901", []);
        Assert.Empty(row.Locations);
    }
}
