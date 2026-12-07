using Apia.Composition;
using Apia.Identity;
using Timelines.Entities;

namespace Timelines.Identity;

/// <summary>The identities of the timeline entities, shared by every backend.</summary>
public sealed class TimelineIdentities() : IdentitiesEnvelope(
    new EmptyIdentities()
        .With(new TimelineId())
        .With(new PostId())
        .With(new TagId())
);
