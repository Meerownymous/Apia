namespace Timelines.UseCases.TimelineCreation;

/// <summary>A person's wish for a new timeline of the given title.</summary>
public sealed record CreateTimeline(Guid OwnerId, string Title);
