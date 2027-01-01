using Apia.Test.Shared.Planting;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;

namespace Timelines.Tests.Scenarios;

/// <summary>Post with one image, in the timeline it belongs to.</summary>
// Posted on 1 January 2026.
public sealed class BelongingImagePost(Guid postId, Guid imageId, string caption, params IBelonging<Post>[] belongings)
    : BelongingEnvelope<Timeline>(timeline =>
        new PlantableEntity<Post>(
            new Post(
                postId,
                timeline.TimelineId,
                timeline.OwnerId,
                PostKind.Text,
                caption,
                new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                new PostContent(ContentKind.Image, imageId)
            ),
            belongings
        )
    );
