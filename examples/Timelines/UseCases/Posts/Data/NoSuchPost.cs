using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases.Posts.Data;

/// <summary>The outcome of a request naming a post the person does not have.</summary>
public readonly record struct NoSuchPost(Guid PostId);
