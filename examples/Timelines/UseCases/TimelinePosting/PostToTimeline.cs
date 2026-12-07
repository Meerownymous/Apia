using Timelines.Entities;

namespace Timelines.UseCases.TimelinePosting;

/// <summary>A person's wish to remember a place, a link or a text in one of their timelines.</summary>
public sealed record PostToTimeline(Guid OwnerId, Guid TimelineId, PostKind Kind, string Content);
