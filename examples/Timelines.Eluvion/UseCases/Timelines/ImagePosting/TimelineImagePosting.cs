using Apia.Eluvion;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;

namespace Timelines.Eluvion.UseCases.Timelines.ImagePosting;

/// <summary>Posts a picture with a caption to a person's timeline.</summary>
public sealed class TimelineImagePosting(IMemorizing memorizing, Func<DateTime> now, IContent picture)
    : UseCaseEnvelope<TimelineImagePosting.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(seed =>
    {
        var branch = memorizing.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownTimeline(branch), new UnsafeImage())
            .Craft(new WishAsImagePost(now))
            .Effect(new ImagePostInBranch(branch, picture))
            .Craft(new Succeeded<ImagePost>())
            .CraftOrElse(
                new CommittedBranch<Success>(branch, "The timeline changed in the meantime. Try again."),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to post a picture with a caption.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, string Caption, string MediaType);
}
