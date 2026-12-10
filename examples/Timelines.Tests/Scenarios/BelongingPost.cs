using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;

namespace Timelines.Tests.Scenarios;

/// <summary>A text post in the timeline it belongs to, with whatever belongs to the post.</summary>
public sealed class BelongingPost : BelongingEnvelope<Timeline>
{
    /// <summary>A post under an id of its own, posted on 1 January 2026.</summary>
    public BelongingPost(string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(Guid.NewGuid),
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            content,
            belongings
        ) { }

    /// <summary>A post under the given id, posted on 1 January 2026.</summary>
    public BelongingPost(Guid postId, string content, params IBelonging<Post>[] belongings)
        : this(
            postId,
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            content,
            belongings
        ) { }

    /// <summary>A post under an id of its own, posted at the given moment.</summary>
    public BelongingPost(DateTime postedAt, string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(Guid.NewGuid),
            postedAt,
            content,
            belongings
        ) { }

    /// <summary>A post under the given id, posted at the given moment.</summary>
    public BelongingPost(Guid postId, DateTime postedAt, string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(() => postId),
            postedAt,
            content,
            belongings
        ) { }

    private BelongingPost(Lazy<Guid> postId, DateTime postedAt, string content, IBelonging<Post>[] belongings)
        : base(timeline =>
            new Seed<Post>(
                new Post(postId.Value, timeline.TimelineId, timeline.OwnerId, PostKind.Text, content, Guid.Empty, postedAt),
                belongings
            )
        ) { }
}
