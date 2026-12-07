using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts.Data;
using Timelines.UseCases.Tags.Data;
using Timelines.UseCases.Tags.Shared;

namespace Timelines.UseCases.Posts.PostDeletion;

/// <summary>Deletes a post of the person together with its tags.</summary>
public sealed class PostDeletion(IBranches branches)
    : UseCaseEnvelope<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await Owns(branch.Recall(), wish);
        return !owns
            ? new NoSuchPost(wish.PostId)
            : await branch.Delete<Post>(wish.PostId)
                .Then(() => DeleteTags(branch, [wish.PostId]))
                .Then(branch.Commit) is { Value: Stale stale }
                    ? stale
                    : new Deleted(wish.PostId);
    })
{
    /// <summary>A person's wish to forget one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);

    /// <summary>Whether the post the wish names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Vault<Post>()
            .Entity(wish.PostId)
            .Match(post => post.OwnerId == wish.OwnerId, _ => false);

    /// <summary>Deletes every tag on any of the posts.</summary>
    private static async Task DeleteTags(IBranch branch, IReadOnlyCollection<Guid> postIds)
    {
        await foreach (var tag in branch.Aggregate(
            new TagsOfPosts(postIds)
        ))
            await branch.Delete<Tag>(tag.TagId);
    }
}
