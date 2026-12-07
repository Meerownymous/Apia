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

namespace Timelines.UseCases.Posts.ByOwnerAndTag;

/// <summary>Every post of the person that carries the label, across all their timelines.</summary>
public sealed class PostsByOwnerAndTagQuery(Guid ownerId, string label) : AggregateQueryEnvelope<Post>(
    recall => Tagged(ownerId, label, recall)
)
{
    private static async IAsyncEnumerable<Post> Tagged(Guid ownerId, string label, IRecall recall)
    {
        var tagged = await recall.Vault<Tag>()
            .Matching(tag => tag.OwnerId == ownerId && tag.Label == label)
            .Select(tag => tag.PostId)
            .ToListAsync();
        await foreach (var post in
            recall.Vault<Post>()
                .Matching(post => tagged.Contains(post.PostId))
        )
            yield return post;
    }
}
