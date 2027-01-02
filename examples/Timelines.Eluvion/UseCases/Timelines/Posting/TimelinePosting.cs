using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using Replycate;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Timelines.Posting;

/// <summary>Posts a place, a link or a text to a person's timeline.</summary>
public sealed class TimelinePosting(IMemorizing memorizing, Func<DateTime> now)
    : UseCaseEnvelope<TimelinePosting.Wish, OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>(seed =>
    {
        var branch = memorizing.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownTimeline(branch), new UnfitText())
            .Craft(new WishAsPost(now))
            .Effect(new InBranch<Post>(branch))
            .Craft(new Succeeded<Post>())
            .CraftOrElse(
                new CommittedBranch<Done>(branch, new Conflict("The timeline changed in the meantime. Try again.")),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to post a place, a link or a text.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, PostKind Kind, string Text);
}
