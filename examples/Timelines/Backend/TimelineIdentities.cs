using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;

namespace Timelines.Backend;

/// <summary>The identities of the timeline entities, shared by every backend.</summary>
public sealed class TimelineIdentities() : IdentitiesEnvelope(
    new EmptyIdentities()
        .With(new TimelineIdentity())
        .With(new PostIdentity())
        .With(new TagIdentity())
        .With<BlobHead<Photo>>(head => head.Id)
);
