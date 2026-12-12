using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;

namespace Timelines.Tests.Scenarios;

/// <summary>A post in the timeline it belongs to that shows the video of the given id, posted on 1 January 2026.</summary>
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
