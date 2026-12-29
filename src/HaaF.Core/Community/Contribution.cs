namespace HaaF.Core.Community;

/// <summary>
/// A HaaF user's proposed improvement; not itself an accepted HaaS fact.
/// </summary>
public sealed record Contribution(
    Guid Id,
    Guid AuthorUserId,
    string TargetEntityType,
    string TargetEntityId,
    string ProposedChange,
    DateTimeOffset SubmittedAtUtc);
