using Apia.Blobs;
using Apia.Composition;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;

namespace Timelines.Backend;

/// <summary>The timeline entities, shared by every backend, the pictures of photos in the given contents.</summary>
public sealed class TimelineBlueprints(IContents pictures) : BlueprintsEnvelope(
    new Blueprint<Timeline>(new TimelineIdentity()),
    new Blueprint<Post>(new PostIdentity()),
    new Blueprint<Tag>(new TagIdentity()),
    new Blueprint<Photo>(
        new PhotoIdentity(),
        new BlobFeature(pictures)
    )
);
