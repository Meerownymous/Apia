using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Posts.Deletion;

/// <summary>Deletes a person's post and its tags.</summary>
// Its images and videos are deleted too, unless another post shows them.
public sealed class PostDeletion(IMemorizing memorizing)
    : UseCaseEnvelope<PostDeletion.Wish, OneOf<Success, NoSuch<Guid>, Conflict>>(seed =>
    {
        var branch = memorizing.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownPost(branch))
            .Craft(new PostInWish(branch))
            .Effect(new DeletionsInBranch<Post>(branch))
            .Effect(new TagDeletionsInBranch(branch))
            .Effect(new BlobDeletionsInBranch(branch))
            .Craft(new Succeeded<Post[]>())
            .CraftOrElse(
                new CommittedBranch<Success>(branch, "The post or its images and videos changed in the meantime. Try again."),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to delete a post.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);
}
