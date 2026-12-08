using Apia;
using Apia.Blobs;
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
    : UseCaseEnvelope<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await Owns(branch.Recall(), wish);
        return !owns
            ? new NoSuchPost(wish.PostId)
            : await branch.Delete<Post>(wish.PostId)
                .Then(() => DeleteTags(branch, wish.PostId))
                .Then(() => branch.Delete<Blob<Photo>>(wish.PostId))
                .Then(branch.Commit) is { Value: Stale stale }
                    ? stale
                    : new Deleted(wish.PostId);
    })
{
    /// <summary>A person's wish to forget one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);

    /// <summary>Whether the post is the person's, read by id, so the commit protects the answer.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Entity<Post>(wish.PostId)
            .Match(post => post.OwnerId == wish.OwnerId, _ => false);

    /// <summary>Deletes every tag on the post.</summary>
    private static async Task DeleteTags(IBranch branch, Guid postId)
    {
        await foreach (var tag in
            branch.Aggregate(
                new TagsOfPostsQuery([postId])
            )
        )
            await branch.Delete<Tag>(tag.TagId);
    }
}
