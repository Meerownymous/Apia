using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;
using Timelines.Eluvion.UseCases.Posts;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Timelines.Deletion;

/// <summary>Deletes a person's timeline, with its posts and their tags.</summary>
// Images and videos are deleted too, unless a post in another timeline shows them.
public sealed class TimelineDeletion(IMemorizing memorizing)
    : UseCaseEnvelope<TimelineDeletion.Wish, OneOf<Success, NoSuch<Guid>, Conflict>>(seed =>
    {
        var branch = memorizing.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownTimeline(branch))
            .Effect(new TimelineDeletionInBranch(branch))
            .Craft(new PostsOfTimeline(branch))
            .Effect(new DeletionsInBranch<Post>(branch))
            .Effect(new TagDeletionsInBranch(branch))
            .Effect(new BlobDeletionsInBranch(branch))
            .Craft(new Succeeded<Post[]>())
            .CraftOrElse(
                new CommittedBranch<Success>(branch, "The timeline or its posts changed in the meantime. Try again."),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to delete a timeline.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);
}
