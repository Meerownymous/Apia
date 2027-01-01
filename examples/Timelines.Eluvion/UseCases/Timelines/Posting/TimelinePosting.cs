using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using OneOf.Types;
using Timelines.UseCases.Posts;

namespace Timelines.Eluvion.UseCases.Timelines.Posting;

/// <summary>Posts a place, a link or a text to a person's timeline.</summary>
public sealed class TimelinePosting(IMemorizing memorizing, Func<DateTime> now)
    : UseCaseEnvelope<TimelinePosting.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(seed =>
    {
        var branch = memorizing.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownTimeline(branch), new UnfitText())
            .Craft(new WishAsPost(now))
            .Effect(new InBranch<Post>(branch))
            .Craft(new Succeeded<Post>())
            .CraftOrElse(
                new CommittedBranch<Success>(branch, "The timeline changed in the meantime. Try again."),
                (_, conflict) => conflict
            );
    })
{
    /// <summary>Wish to post a place, a link or a text.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, PostKind Kind, string Text);
}
