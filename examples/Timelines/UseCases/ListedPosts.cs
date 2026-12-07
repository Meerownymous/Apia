using Apia.Memory;
using Apia.Query;
using Timelines.Entities;

namespace Timelines.UseCases;

/// <summary>The given posts with their labels, newest first.</summary>
public sealed record ListedPosts(IReadOnlyCollection<Post> Posts) : IAggregateQuery<ListedPost>
{
    public async IAsyncEnumerable<ListedPost> Results(IRecall recall)
    {
        var ids = Posts.Select(post => post.PostId).ToList();
        var labels = (await recall.Vault<Tag>().Matching(tag => ids.Contains(tag.PostId)).ToListAsync())
            .ToLookup(tag => tag.PostId, tag => tag.Label);
        foreach (var post in Posts.OrderByDescending(post => post.PostedAt).ThenBy(post => post.PostId))
            yield return new ListedPost(post, labels[post.PostId].Order().ToList());
    }
}
