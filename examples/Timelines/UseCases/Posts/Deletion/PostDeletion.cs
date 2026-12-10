using Apia;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;

namespace Timelines.UseCases.Posts.Deletion;

/// <summary>Deletes a post of the person together with its tags and its photo.</summary>
public sealed class PostDeletion(IBranches branches)
    : UseCaseEnvelope<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var known = await branch.Recall()
            .Entity<Post>(wish.PostId)
            .Match(_ => true, _ => false);
        return await answer.Require(known, () => new NoSuchPost(wish.PostId))
            .Then(async () =>
            {
                await branch.Delete<Post>(wish.PostId);
                await DeleteTags(branch, wish.PostId);
                await branch.Delete<AsBlob<Photo>>(wish.PostId);
                return await branch.Commit() is { Value: Stale stale } ? stale : new Deleted(wish.PostId);
            });
    })
{
    /// <summary>A person's wish to forget one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);

    /// <summary>Deletes every tag on the post.</summary>
    private static async Task DeleteTags(IBranch branch, Guid postId)
    {
        await foreach (var tag in
            branch.Aggregate(
                new TagsByPostsQuery([postId])
            )
        )
            await branch.Delete<Tag>(tag.TagId);
    }
}
