using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;

namespace Timelines.Tests.Scenarios;

/// <summary>A text post in the timeline it belongs to, with whatever belongs to the post.</summary>
public sealed class PostOfTimeline : BelongingEnvelope<Timeline>
{
    /// <summary>A post under an id of its own, posted on 1 January 2026.</summary>
    public PostOfTimeline(string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(Guid.NewGuid),
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            content,
            belongings
        ) { }

    /// <summary>A post under the given id, posted on 1 January 2026.</summary>
    public PostOfTimeline(Guid postId, string content, params IBelonging<Post>[] belongings)
        : this(
            postId,
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            content,
            belongings
        ) { }

    /// <summary>A post under an id of its own, posted at the given moment.</summary>
    public PostOfTimeline(DateTime postedAt, string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(Guid.NewGuid),
            postedAt,
            content,
            belongings
        ) { }

    /// <summary>A post under the given id, posted at the given moment.</summary>
    public PostOfTimeline(Guid postId, DateTime postedAt, string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(() => postId),
            postedAt,
            content,
            belongings
        ) { }

    private PostOfTimeline(Lazy<Guid> postId, DateTime postedAt, string content, IBelonging<Post>[] belongings)
        : base(timeline =>
            new Seed<Post>(
                new Post(postId.Value, timeline.TimelineId, timeline.OwnerId, PostKind.Text, content, postedAt),
                belongings
            )
        ) { }
}
