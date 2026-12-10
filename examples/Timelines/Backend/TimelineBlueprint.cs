using Apia.Memory.Blobs;
using Apia.Memory.Blueprints;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;

namespace Timelines.Backend;

/// <summary>The timeline entities, the pictures of photos in the given contents.</summary>
public sealed class TimelineBlueprint(IContents pictures) : BlueprintEnvelope(
    new EntityBlueprint<Timeline>(new TimelineIdentity()),
    new EntityBlueprint<Post>(new PostIdentity()),
    new EntityBlueprint<Tag>(new TagIdentity()),
    new EntityBlueprint<Photo>(
        new PhotoIdentity(),
        new BlobFeature(pictures)
    )
);
