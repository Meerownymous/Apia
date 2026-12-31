using Apia;
using Apia.Memory;
using OneOf;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Timelines;

namespace Timelines.UseCases.Posts.ByTimeline;

/// <summary>Posts in a person's timeline with their labels, newest first.</summary>
public sealed class PostsByTimeline(IRecall recall)
    : UseCaseEnvelope<PostsByTimeline.Wish, OneOf<IReadOnlyList<PostsByTimeline.LabelledPost>, NoSuchTimeline>>(async wish =>
    {
        var known = await recall.Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        return !known
            ? new NoSuchTimeline(wish.TimelineId)
            : await recall.Aggregate(
                new PostsAndLabelsQuery(new PostsByTimelineQuery(wish.TimelineId))
            ).Select(Labelled)
                .ToListAsync();
    })
{
    /// <summary>Wish to read the posts in a timeline.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Post with its labels.</summary>
    public sealed record LabelledPost(LabelledPost.ShownPost Post, IReadOnlyList<string> Labels)
    {
        /// <summary>Text of a post, with its place, its time and the kind of what it shows.</summary>
        public sealed record ShownPost(
            Guid PostId,
            Guid TimelineId,
            string Kind,
            string Text,
            DateTime PostedAt
        );
    }

    private static LabelledPost Labelled(PostAndLabels stored) =>
        new(
            new LabelledPost.ShownPost(
                stored.Post.PostId,
                stored.Post.TimelineId,
                ShownKind(stored.Post),
                stored.Post.Text,
                stored.Post.PostedAt
            ),
            stored.Labels
        );

    private static string ShownKind(Post post) =>
        post.Contents.Select(content => $"{content.Kind}")
            .FirstOrDefault($"{post.Kind}");
}
