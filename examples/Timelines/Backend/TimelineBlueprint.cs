using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;

namespace Timelines.Backend;

/// <summary>The timeline entities, the pictures of images and the footage of videos in the given contents.</summary>
public sealed class TimelineBlueprint(IContents contents) : BlueprintEnvelope(
    new EntityBlueprint<Timeline>(new TimelineIdentity()),
    new EntityBlueprint<Post>(new PostIdentity()),
    new EntityBlueprint<Tag>(new TagIdentity()),
    new EntityBlueprint<Image>(
        new ImageIdentity(),
        new BlobFeature(contents)
    ),
    new EntityBlueprint<Video>(
        new VideoIdentity(),
        new BlobFeature(contents)
    )
);
