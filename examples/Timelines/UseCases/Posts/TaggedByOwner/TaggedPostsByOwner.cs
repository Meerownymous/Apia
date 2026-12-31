using Apia;
using Apia.Memory;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.UseCases.Posts.TaggedByOwner;

/// <summary>Posts with a label from all timelines of a person, newest first.</summary>
public sealed class TaggedPostsByOwner(IRecall recall) : UseCaseEnvelope<TaggedPostsByOwner.Wish, IReadOnlyList<TaggedPostsByOwner.LabelledPost>>(
    async wish =>
        await recall
            .Aggregate(
                new PostsAndLabelsQuery(new TaggedPostsQuery(wish.OwnerId, wish.Label))
            ).Select(Labelled)
            .ToListAsync()
)
{
    /// <summary>Wish to find all your own posts with a label.</summary>
    public sealed record Wish(Guid OwnerId, string Label);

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
