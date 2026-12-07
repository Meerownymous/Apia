namespace Timelines.UseCases.TimelineDeletion;

/// <summary>A person's wish to forget one of their timelines with everything in it.</summary>
public sealed record DeleteTimeline(Guid OwnerId, Guid TimelineId);
