using Apia.Composition;
using Apia.Identity;
using Timelines.Posts;
using Timelines.Tags;
using Timelines.Timelines;

namespace Timelines.Backend;

/// <summary>The identities of the timeline entities, shared by every backend.</summary>
public sealed class TimelineIdentities() : IdentitiesEnvelope(
    new EmptyIdentities()
        .With(new TimelineId())
        .With(new PostId())
        .With(new TagId())
);
