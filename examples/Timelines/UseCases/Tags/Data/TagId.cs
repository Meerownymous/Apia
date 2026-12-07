using Apia.Identity;
using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

namespace Timelines.UseCases.Tags.Data;

/// <summary>A tag is stored under its own id.</summary>
public sealed class TagId() : IdentityEnvelope<Tag>(entity => entity.TagId);
