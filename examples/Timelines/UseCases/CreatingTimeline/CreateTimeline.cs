namespace Timelines.UseCases.CreatingTimeline;

/// <summary>A person's wish for a new timeline of the given title.</summary>
public sealed record CreateTimeline(Guid OwnerId, string Title);
