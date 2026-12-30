namespace Timelines.UseCases.Timelines;

/// <summary>Collection of things a person wants to remember, such as travel, reading or recipes.</summary>
public sealed record Timeline(Guid TimelineId, Guid OwnerId, string Title);
