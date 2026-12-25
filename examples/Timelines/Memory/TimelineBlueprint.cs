using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Videos;

namespace Timelines.Memory;

/// <summary>The blueprint of the timelines, with their posts, tags, images and videos.</summary>
public sealed class TimelineBlueprint() : BlueprintEnvelope(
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
        new BlobFeature()
    ),
    new EntityBlueprint<Video>(
        new VideoIdentity(),
        new BlobFeature()
    )
);
