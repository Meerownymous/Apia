using Apia.Memory;
using Apia.Query;
using Timelines.UseCases.Posts.Data;
using Timelines.UseCases.Tags.Data;

namespace Timelines.UseCases.Posts.TaggedPostListing;

/// <summary>Every post of the person that carries the label, across all their timelines.</summary>
public sealed class OwnedPostsTagged(Guid ownerId, string label) : AggregateQueryEnvelope<Post>(
    recall => Tagged(ownerId, label, recall)
)
{
    private static async IAsyncEnumerable<Post> Tagged(Guid ownerId, string label, IRecall recall)
    {
        var tagged = await recall.Vault<Tag>()
            .Matching(tag => tag.OwnerId == ownerId && tag.Label == label)
            .Select(tag => tag.PostId)
            .ToListAsync();
        await foreach (var post in recall.Vault<Post>()
            .Matching(post => tagged.Contains(post.PostId))
        )
            yield return post;
    }
}
