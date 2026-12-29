using HaaF.Core.Community;

namespace HaaF.Tests;

public sealed class ContributionTests
{
    [Fact]
    public void ContributionPreservesAttributionAndTarget()
    {
        var author = Guid.NewGuid();
        var contribution = new Contribution(
            Guid.NewGuid(), author, "Event", "event-42",
            "Review the date based on a primary source",
            DateTimeOffset.UtcNow);

        Assert.Equal(author, contribution.AuthorUserId);
        Assert.Equal("Event", contribution.TargetEntityType);
        Assert.Equal("event-42", contribution.TargetEntityId);
    }
}
