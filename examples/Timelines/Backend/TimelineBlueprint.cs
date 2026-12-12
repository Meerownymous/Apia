using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;

namespace Timelines.Backend;

/// <summary>
/// The timeline entities, timelines by their owners, posts by their owners and by their timelines, tags by their owners
/// and labels and by their posts, the pictures of images and the footage of videos in the given contents.
/// </summary>
public sealed class TimelineBlueprint(IContents contents) : BlueprintEnvelope(
    new EntityBlueprint<Timeline>(
        new TimelineIdentity(),
        new EntityIndexes<Timeline>(timeline => timeline.OwnerId)
    ),
    new EntityBlueprint<Post>(
        new PostIdentity(),
        new EntityIndexes<Post>(
            post => post.OwnerId,
            post => post.TimelineId
        )
    ),
    new EntityBlueprint<Tag>(
        new TagIdentity(),
        new EntityIndexes<Tag>(
            tag => new { tag.OwnerId, tag.Label },
            tag => tag.PostId
        )
    ),
    new EntityBlueprint<Image>(
        new ImageIdentity(),
        new BlobFeature(contents)
    ),
    new EntityBlueprint<Video>(
        new VideoIdentity(),
        new BlobFeature(contents)
    )
);
