using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;

namespace Timelines.UseCases.DeletingPost;

/// <summary>Deletes a post of the person together with its tags.</summary>
public sealed class PostDeletion(IBranches branches)
    : UseCaseEnvelope<DeletePost, OneOf<Deleted, NoSuchPost, Stale>>(
        new AsUseCase<DeletePost, OneOf<Deleted, NoSuchPost, Stale>>(async request =>
        {
            var branch = branches.Branch();
            return await (await branch.Recall().Vault<Post>().Entity(request.PostId))
                .Match(
                    post => post.OwnerId == request.OwnerId
                        ? Forgotten(branch, request.PostId)
                        : Unknown(request),
                    _ => Unknown(request)
                );
        })
    )
{
    private static async Task<OneOf<Deleted, NoSuchPost, Stale>> Forgotten(IBranch branch, Guid postId)
    {
        await branch.Delete<Post>(postId);
        await foreach (var tag in branch.Recall().Aggregate(new TagsOfPosts([postId])))
            await branch.Delete<Tag>(tag.TagId);
        return (await branch.Commit()).Match<OneOf<Deleted, NoSuchPost, Stale>>(
            _ => new Deleted(postId),
            stale => stale
        );
    }

    private static Task<OneOf<Deleted, NoSuchPost, Stale>> Unknown(DeletePost request)
        => Task.FromResult<OneOf<Deleted, NoSuchPost, Stale>>(new NoSuchPost(request.PostId));
}
