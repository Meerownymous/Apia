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
        /// <summary>Text of a post, with its place, its time and the kinds of its media.</summary>
        public sealed record ShownPost(
            Guid PostId,
            Guid TimelineId,
            PostKind Kind,
            string Text,
            DateTime PostedAt,
            IReadOnlyList<ShownPost.ShownContent> Contents
        )
        {
            /// <summary>Kind of an image or a video in a post.</summary>
            public sealed record ShownContent(ContentKind Kind);
        }
    }

    private static LabelledPost Labelled(PostAndLabels stored) =>
        new(
            new LabelledPost.ShownPost(
                stored.Post.PostId,
                stored.Post.TimelineId,
                stored.Post.Kind,
                stored.Post.Text,
                stored.Post.PostedAt,
                stored.Post.Contents.Select(content => new LabelledPost.ShownPost.ShownContent(content.Kind))
                    .ToList()
            ),
            stored.Labels
        );
}
