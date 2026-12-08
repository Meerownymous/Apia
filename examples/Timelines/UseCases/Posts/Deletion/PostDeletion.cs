using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Posts.Deletion;

/// <summary>Deletes a post of the person together with its tags and its photo.</summary>
public sealed class PostDeletion(IBranches branches)
    : UseCaseEnvelope<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await new PostOwnership(branch.Recall(), wish.OwnerId)
            .Includes(wish.PostId);
        return !owns
            ? new NoSuchPost(wish.PostId)
            : await branch.Delete<Post>(wish.PostId)
                .Then(() =>
                    new TagsOfPostsDeletion([wish.PostId])
                        .Stage(branch)
                )
                .Then(() =>
                    new PhotosOfPostsDeletion([wish.PostId])
                        .Stage(branch)
                )
                .Then(branch.Commit) is { Value: Stale stale }
                    ? stale
                    : new Deleted(wish.PostId);
    })
{
    /// <summary>A person's wish to forget one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);
}
