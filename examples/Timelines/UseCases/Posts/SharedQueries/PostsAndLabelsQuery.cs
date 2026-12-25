using Apia;
using Apia.Memory;
using Apia.Query;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Posts.SharedQueries;

/// <summary>A query for the posts of the given query together with their labels, the newest first.</summary>
public sealed class PostsAndLabelsQuery(IAggregateQuery<Post> posts) : AggregateQueryEnvelope<PostAndLabels>(
    recall => Labelled(posts, recall)
)
{
    private static async IAsyncEnumerable<PostAndLabels> Labelled(IAggregateQuery<Post> posts, IRecall recall)
    {
        var foundPosts = await recall.Aggregate(posts)
            .ToListAsync();
        var ids = foundPosts.Select(post => post.PostId)
            .ToHashSet();
        var labels = await recall.Entities<Tag>()
            .Matching(tag => ids.Contains(tag.PostId))
            .ToLookupAsync(tag => tag.PostId, tag => tag.Label);
        foreach (var post in
            foundPosts.OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
        )
            yield return new PostAndLabels(
                post,
                labels[post.PostId].Order()
                    .ToList()
            );
    }
}
