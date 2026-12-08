using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Clock;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Posting;

/// <summary>Posts a place, a link or a text into a timeline of the person.</summary>
public sealed class TimelinePosting(IBranches branches, IClock clock)
    : UseCaseEnvelope<TimelinePosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var owns = await new TimelineOwnership(branch.Recall(), wish.OwnerId)
            .Includes(wish.TimelineId);
        var acceptable = Acceptable(wish);
        var post = NewPost(wish, clock);
        return await answer.Require(owns, () => new NoSuchTimeline(wish.TimelineId))
            .Require(acceptable, () => Refusal(wish))
            .Then(async () =>
            {
                await branch.Save(post);
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
            });
    })
{
    /// <summary>A person's wish to remember a place, a link or a text in one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, PostKind Kind, string Content);

    /// <summary>Why the content of the wish cannot be remembered.</summary>
    private static Unacceptable Refusal(Wish wish) =>
        new($"A {wish.Kind} cannot be remembered from \"{wish.Content}\".");

    /// <summary>The post the wish asks for, posted at this moment.</summary>
    private static Post NewPost(Wish wish, IClock clock) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, wish.Kind, wish.Content, clock.Moment());

    /// <summary>Whether the content is what the kind remembers: a web address for a link, some words otherwise.</summary>
    private static bool Acceptable(Wish wish) =>
        wish.Kind == PostKind.Link
            ? Uri.TryCreate(wish.Content, UriKind.Absolute, out var address)
                && address.Scheme is "http" or "https"
            : !string.IsNullOrWhiteSpace(wish.Content);
}
