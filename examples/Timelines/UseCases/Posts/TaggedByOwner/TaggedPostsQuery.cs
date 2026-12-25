using Apia;
using Apia.Memory;
using Apia.Query;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Posts.TaggedByOwner;

/// <summary>A query for every post with a label in all timelines of a person.</summary>
public sealed class TaggedPostsQuery(Guid ownerId, string label) : AggregateQueryEnvelope<Post>(
    recall => Tagged(ownerId, label, recall)
)
{
    private static async IAsyncEnumerable<Post> Tagged(Guid ownerId, string label, IRecall recall)
    {
        var taggedIds = await recall.Entities<Tag>()
            .Matching(tag => tag.OwnerId == ownerId && tag.Label == label)
            .Select(tag => tag.PostId)
            .ToHashSetAsync();
        await foreach (var post in
            recall.Entities<Post>()
                .Matching(post => taggedIds.Contains(post.PostId))
        )
            yield return post;
    }
}
