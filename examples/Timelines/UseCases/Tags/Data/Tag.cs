using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases.Tags.Data;

/// <summary>A label on one post, stored with the post's owner so that a person finds it across their timelines.</summary>
public sealed record Tag(Guid TagId, Guid PostId, Guid OwnerId, string Label);
