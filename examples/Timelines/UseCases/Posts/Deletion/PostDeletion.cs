using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Posts.Deletion;

/// <summary>Deletes a post of the person together with its tags.</summary>
public sealed class PostDeletion(IBranches branches)
    : UseCaseEnvelope<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(
        stale => stale,
        async (wish, answer) =>
        {
            var branch = branches.Branch();
            var owns = await new PostOwnership(branch.Recall(), wish.OwnerId)
                .Includes(wish.PostId);
            await branch.Delete<Post>(wish.PostId);
            await new TagsOfPostsDeletion([wish.PostId])
                .Stage(branch);
            return await answer.When(!owns, () => new NoSuchPost(wish.PostId))
                .ElseCommit(
                    branch,
                    new Deleted(wish.PostId)
                );
        }
    )
{
    /// <summary>A person's wish to forget one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);
}
