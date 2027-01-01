using Apia.Test.Shared.Planting;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines;

namespace Timelines.Tests.Scenarios;

/// <summary>Text post in the timeline it belongs to, with its own belongings.</summary>
public sealed class BelongingPost : BelongingEnvelope<Timeline>
{
    /// <summary>Post with a new id, posted on 1 January 2026.</summary>
    public BelongingPost(string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(Guid.NewGuid),
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            content,
            belongings
        ) { }

    /// <summary>Post with this id, posted on 1 January 2026.</summary>
    public BelongingPost(Guid postId, string content, params IBelonging<Post>[] belongings)
        : this(
            postId,
            new DateTime(2026, 1, 1, 12, 1, 0, DateTimeKind.Utc),
            content,
            belongings
        ) { }

    /// <summary>Post with a new id, posted at this time.</summary>
    public BelongingPost(DateTime postedAt, string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(Guid.NewGuid),
            postedAt,
            content,
            belongings
        ) { }

    public BelongingPost(Guid postId, DateTime postedAt, string content, params IBelonging<Post>[] belongings)
        : this(
            new Lazy<Guid>(() => postId),
            postedAt,
            content,
            belongings
        ) { }

    private BelongingPost(Lazy<Guid> postId, DateTime postedAt, string content, IBelonging<Post>[] belongings)
        : base(timeline =>
            new PlantableEntity<Post>(
                new Post(postId.Value, timeline.TimelineId, timeline.OwnerId, PostKind.Text, content, postedAt),
                belongings
            )
        ) { }
}
