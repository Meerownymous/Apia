namespace Timelines.UseCases.Timelines;

/// <summary>Outcome: the person has no such timeline.</summary>
public readonly record struct NoSuchTimeline(Guid TimelineId);
