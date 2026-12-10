namespace Timelines.UseCases.Timelines;

/// <summary>The outcome that the person has no such timeline.</summary>
public readonly record struct NoSuchTimeline(Guid TimelineId);
