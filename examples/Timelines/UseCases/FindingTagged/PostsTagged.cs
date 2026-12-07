using Apia.Memory;
using Apia.Query;
using Timelines.Entities;

namespace Timelines.UseCases.FindingTagged;

/// <summary>Every post of the person that carries the label, across all their timelines.</summary>
public sealed record PostsTagged(Guid OwnerId, string Label) : IAggregateQuery<Post>
{
    public async IAsyncEnumerable<Post> Results(IRecall recall)
    {
        var tagged = await recall.Vault<Tag>()
            .Matching(tag => tag.OwnerId == OwnerId && tag.Label == Label)
            .Select(tag => tag.PostId)
            .ToListAsync();
        await foreach (var post in recall.Vault<Post>().Matching(post => tagged.Contains(post.PostId)))
            yield return post;
    }
}
