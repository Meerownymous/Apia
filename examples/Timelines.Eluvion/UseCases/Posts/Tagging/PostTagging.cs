using Apia.Eluvion;
using Apia.Memory.Branch;
using Eluvion.Fact;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using Replycate;
using Timelines.UseCases.Tags;

namespace Timelines.Eluvion.UseCases.Posts.Tagging;

/// <summary>Adds a label to a person's post.</summary>
// Adding the same label again changes nothing.
public sealed class PostTagging(IMemorizing memorizing)
    : UseCaseEnvelope<PostTagging.Wish, OneOf<Done, NoSuch<Guid>, Unacceptable, Conflict>>(seed =>
    {
        var branch = memorizing.NewBranch();
        return seed
            .VerifiedAgainst(new UnknownPost(branch), new BlankLabel())
            .Craft(new WishAsTag())
            .Effect(new InBranch<Tag>(branch))
            .CraftOrElse(
                new CommittedBranch(branch, new Conflict("The post changed in the meantime. Try again.")),
                (_, conflict) => conflict
            ).RetriedOn(new Any<Conflict>(), attempts: 2);
    })
{
    /// <summary>Wish to label a post.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId, string Label);
}
