namespace Timelines.UseCases.ListingTimeline;

/// <summary>A person's wish to read the posts of one of their timelines.</summary>
public sealed record ListTimeline(Guid OwnerId, Guid TimelineId);
