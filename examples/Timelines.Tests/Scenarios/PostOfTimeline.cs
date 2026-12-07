using Apia.Seeding;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.Tests.Scenarios;

/// <summary>A text posted in the timeline it belongs to, with whatever belongs to the post.</summary>
public sealed class PostOfTimeline(
    Guid postId,
    DateTime postedAt,
    string content,
    params IBelonging<Post>[] belongings
)
    : IBelonging<Timeline>
{
    /// <summary>A post whose id and moment the test leaves open.</summary>
    public PostOfTimeline(string content, params IBelonging<Post>[] belongings)
        : this(Guid.NewGuid(), content, belongings) { }

    /// <summary>A post the test asks for by its id.</summary>
    public PostOfTimeline(Guid postId, string content, params IBelonging<Post>[] belongings)
        : this(
            postId,
            new StepClock()
                .Moment(),
            content,
            belongings
        ) { }

    /// <summary>A post of a moment the test cares about.</summary>
    public PostOfTimeline(DateTime postedAt, string content, params IBelonging<Post>[] belongings)
        : this(Guid.NewGuid(), postedAt, content, belongings) { }

    public IPlantable Of(Timeline timeline) =>
        new Seed<Post>(
            new Post(postId, timeline.TimelineId, timeline.OwnerId, PostKind.Text, content, postedAt),
            belongings
        );
}
