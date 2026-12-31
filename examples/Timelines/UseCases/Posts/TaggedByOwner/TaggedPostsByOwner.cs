using Apia;
using Apia.Memory;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.UseCases.Posts.TaggedByOwner;

/// <summary>Posts with a label from all timelines of a person, newest first.</summary>
public sealed class TaggedPostsByOwner(IRecall recall)
    : UseCaseEnvelope<TaggedPostsByOwner.Wish, IReadOnlyList<TaggedPostsByOwner.LabelledPost>>(async wish =>
        await recall.Aggregate(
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
