using Apia.Memory;
using Apia.Query;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>The posts the given query finds, with their labels, newest first.</summary>
public sealed class PostsAndLabelsQuery(IAggregateQuery<Post> posts) : AggregateQueryEnvelope<PostAndLabels>(
    recall => Labelled(posts, recall)
)
{
    private static async IAsyncEnumerable<PostAndLabels> Labelled(IAggregateQuery<Post> posts, IRecall recall)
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
            yield return new PostAndLabels(
                post,
                labels[post.PostId].Order()
                    .ToList()
            );
    }
}
