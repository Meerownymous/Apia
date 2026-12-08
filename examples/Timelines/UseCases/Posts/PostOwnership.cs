using Apia;
using Apia.Memory;

namespace Timelines.UseCases.Posts;

/// <summary>The posts of one person, as the recall holds them.</summary>
public sealed class PostOwnership(IRecall recall, Guid ownerId) : IOwnership
{
    public async Task<bool> Includes(Guid id) => await
        recall.Entity<Post>(id)
            .Match(post => post.OwnerId == ownerId, _ => false);
}
