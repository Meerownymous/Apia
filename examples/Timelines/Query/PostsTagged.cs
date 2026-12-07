using Apia.Memory;
using Apia.Query;
using Timelines.Entities;

namespace Timelines.Query;

/// <summary>Every post of the person that carries the label, across all their timelines.</summary>
public sealed class PostsTagged(Guid ownerId, string label) : AggregateQueryEnvelope<Post>(
    new AsAggregateQuery<Post>(recall => Tagged(ownerId, label, recall))
)
{
    public Guid OwnerId { get; } = ownerId;

    public string Label { get; } = label;

    private static async IAsyncEnumerable<Post> Tagged(Guid ownerId, string label, IRecall recall)
    {
        var tagged = await recall.Vault<Tag>()
            .Matching(tag => tag.OwnerId == ownerId && tag.Label == label)
            .Select(tag => tag.PostId)
            .ToListAsync();
        await foreach (var post in recall.Vault<Post>().Matching(post => tagged.Contains(post.PostId)))
            yield return post;
    }
}
