using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;
using Timelines.Query;

namespace Timelines.UseCases.DeletingPost;

/// <summary>Deletes a post of the person together with its tags.</summary>
public sealed class PostDeletion(IBranches branches)
    : UseCaseEnvelope<DeletePost, OneOf<Deleted, NoSuchPost, Stale>>(
        new AsUseCase<DeletePost, OneOf<Deleted, NoSuchPost, Stale>>(async request =>
        {
            var branch = branches.Branch();
            if (!await Owns(branch.Recall(), request)) return new NoSuchPost(request.PostId);
            await branch.Delete<Post>(request.PostId);
            await DeleteTags(branch, [request.PostId]);
            return await Committed(branch, new Deleted(request.PostId));
        })
    )
{
    /// <summary>Whether the post the request names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, DeletePost request)
        => await recall.Vault<Post>().Entity(request.PostId)
            .Match(post => post.OwnerId == request.OwnerId, _ => false);

    /// <summary>Deletes every tag on any of the posts.</summary>
    private static async Task DeleteTags(IBranch branch, IReadOnlyCollection<Guid> postIds)
    {
        await foreach (var tag in branch.Recall().Aggregate(new TagsOfPosts(postIds)))
            await branch.Delete<Tag>(tag.TagId);
    }

    /// <summary>The deletion once the branch is committed, or Stale.</summary>
    private static async Task<OneOf<Deleted, NoSuchPost, Stale>> Committed(IBranch branch, Deleted deleted)
        => await branch.Commit().Match(OneOf<Deleted, NoSuchPost, Stale> (_) => deleted, stale => stale);
}
