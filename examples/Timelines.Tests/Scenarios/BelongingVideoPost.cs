using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;

namespace Timelines.Tests.Scenarios;

/// <summary>A post with one video, in the timeline that it belongs to.</summary>
// It is posted on 1 January 2026.
public sealed class BelongingVideoPost(Guid postId, Guid videoId, string caption, params IBelonging<Post>[] belongings)
    : BelongingEnvelope<Timeline>(timeline =>
        new Seed<Post>(
            new Post(
                postId,
                timeline.TimelineId,
                timeline.OwnerId,
                PostKind.Text,
                caption,
                new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
                new PostContent(ContentKind.Video, videoId)
            ),
            belongings
        )
    );
