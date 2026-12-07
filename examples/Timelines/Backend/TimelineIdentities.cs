using Apia.Composition;
using Apia.Identity;
using Timelines.UseCases.Posts.Data;
using Timelines.UseCases.Tags.Data;
using Timelines.UseCases.Timelines.Data;

namespace Timelines.Backend;

/// <summary>The identities of the timeline entities, shared by every backend.</summary>
public sealed class TimelineIdentities() : IdentitiesEnvelope(
    new EmptyIdentities()
        .With(new TimelineId())
        .With(new PostId())
        .With(new TagId())
);
