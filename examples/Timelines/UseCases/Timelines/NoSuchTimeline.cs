namespace Timelines.UseCases.Timelines;

/// <summary>The outcome of a request naming a timeline the person does not have.</summary>
public readonly record struct NoSuchTimeline(Guid TimelineId);
