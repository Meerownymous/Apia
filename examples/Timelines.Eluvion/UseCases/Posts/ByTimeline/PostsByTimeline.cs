using Apia.Memory;
using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;

namespace Timelines.Eluvion.UseCases.Posts.ByTimeline;

/// <summary>Posts in a person's timeline with their labels, newest first.</summary>
public sealed class PostsByTimeline(IRecall recall)
    : UseCaseEnvelope<PostsByTimeline.Wish, OneOf<IReadOnlyList<PostsByTimeline.LabelledPost>, NoSuch<Guid>>>(seed =>
        seed
            .VerifiedAgainst(new UnknownTimeline(recall))
            .Craft(new LabelledPostsOfTimeline(recall))
    )
{
    /// <summary>Wish to read the posts in a timeline.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Text of a post with its labels, its time and the kind of what it shows.</summary>
    public sealed record LabelledPost(Guid PostId, string Kind, string Text, DateTime PostedAt, IReadOnlyList<string> Labels);
}
