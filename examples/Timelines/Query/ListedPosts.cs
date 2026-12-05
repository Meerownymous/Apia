using Apia.Memory;
using Apia.Query;
using Timelines.Entities;

namespace Timelines.Query;

/// <summary>The given posts with their labels, newest first.</summary>
public sealed record ListedPosts(IReadOnlyCollection<Post> Posts) : IAggregateQuery<ListedPost>
{
    public async IAsyncEnumerable<ListedPost> Results(IRecall recall)
    {
        var ids = Posts.Select(post => post.PostId).ToList();
        var tags = await recall.Vault<Tag>().Matching(tag => ids.Contains(tag.PostId)).ToListAsync();
        foreach (var post in Posts.OrderByDescending(post => post.PostedAt).ThenBy(post => post.PostId))
            yield return new ListedPost(
                post,
                tags.Where(tag => tag.PostId == post.PostId).Select(tag => tag.Label).Order().ToList());
    }
}
