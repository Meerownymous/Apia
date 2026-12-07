using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases.Timelines.Data;

/// <summary>The outcome of a request naming a timeline the person does not have.</summary>
public readonly record struct NoSuchTimeline(Guid TimelineId);
