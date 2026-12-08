namespace Timelines.UseCases.Timelines;

/// <summary>A person's collection of remembered things, such as travel, reading or recipes.</summary>
public sealed record Timeline(Guid TimelineId, Guid OwnerId, string Title);
