using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;

namespace Timelines.Backend;

/// <summary>The timelines, posts, tags, images and videos, with pictures and footage kept in the given contents.</summary>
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
