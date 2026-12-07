using Apia.Memory;
using Apia.Query;
using Timelines.Entities;

namespace Timelines.Query;

/// <summary>The posts the given query finds, with their labels, newest first.</summary>
public sealed class ListedPosts(IAggregateQuery<Post> posts) : AggregateQueryEnvelope<ListedPost>(
    new AsAggregateQuery<ListedPost>(recall => Labelled(posts, recall))
)
{
    public IAggregateQuery<Post> Posts { get; } = posts;

    private static async IAsyncEnumerable<ListedPost> Labelled(IAggregateQuery<Post> posts, IRecall recall)
    {
        var found = await recall.Aggregate(posts).ToListAsync();
        var ids = found.Select(post => post.PostId).ToList();
        var labels = await recall.Vault<Tag>()
            .Matching(tag => ids.Contains(tag.PostId))
            .ToLookupAsync(tag => tag.PostId, tag => tag.Label);
        foreach (var post in found.OrderByDescending(post => post.PostedAt).ThenBy(post => post.PostId))
            yield return new ListedPost(post, labels[post.PostId].Order().ToList());
    }
}
