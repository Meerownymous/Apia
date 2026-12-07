using Apia.Memory;
using Apia.Query;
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

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>The posts the given query finds, with their labels, newest first.</summary>
public sealed class PostsWithLabelsQuery(IAggregateQuery<Post> posts) : AggregateQueryEnvelope<PostWithLabels>(
    recall => Labelled(posts, recall)
)
{
    private static async IAsyncEnumerable<PostWithLabels> Labelled(IAggregateQuery<Post> posts, IRecall recall)
    {
        var found = await recall.Aggregate(posts)
            .ToListAsync();
        var ids = found.Select(post => post.PostId)
            .ToList();
        var labels = await recall.Vault<Tag>()
            .Matching(tag => ids.Contains(tag.PostId))
            .ToLookupAsync(tag => tag.PostId, tag => tag.Label);
        foreach (var post in
            found.OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
        )
            yield return new PostWithLabels(
                post,
                labels[post.PostId].Order()
                    .ToList()
            );
    }
}
