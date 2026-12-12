using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Timelines;

namespace Timelines.Backend;

/// <summary>
/// The timeline entities, timelines by their owners, posts by their timelines, tags by their owners and labels and by
/// their posts, the pictures of photos in the given contents.
/// </summary>
public sealed class TimelineBlueprint(IContents pictures) : BlueprintEnvelope(
    new EntityBlueprint<Timeline>(
        new TimelineIdentity(),
        new EntityIndexes<Timeline>(timeline => timeline.OwnerId)
    ),
    new EntityBlueprint<Post>(
        new PostIdentity(),
        new EntityIndexes<Post>(post => post.TimelineId)
    ),
    new EntityBlueprint<Tag>(
        new TagIdentity(),
        new EntityIndexes<Tag>(
            tag => new { tag.OwnerId, tag.Label },
            tag => tag.PostId
        )
    ),
    new EntityBlueprint<Photo>(
        new PhotoIdentity(),
        new BlobFeature(pictures)
    )
);
