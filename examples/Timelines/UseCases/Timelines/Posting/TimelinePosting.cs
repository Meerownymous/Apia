using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Posting;

/// <summary>Posts a place, a link or a text into a timeline of the person.</summary>
public sealed class TimelinePosting(IBranches branches, Func<DateTime> now)
    : UseCaseEnvelope<TimelinePosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var known = await branch.Recall()
            .Entity<Timeline>(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var post = NewPost(wish, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                Acceptable(wish),
                () => Refusal(wish)
            )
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

    /// <summary>The post the wish asks for, showing no blob and posted at this moment.</summary>
    private static Post NewPost(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, wish.Kind, wish.Content, Guid.Empty, now());

    /// <summary>
    /// Whether the content is what the kind remembers: a web address for a link, some words for a place or a text. An
    /// image or a video, which comes with raw data, is refused.
    /// </summary>
    private static bool Acceptable(Wish wish) =>
        wish.Kind switch
        {
            PostKind.Link => Uri.TryCreate(wish.Content, UriKind.Absolute, out var address)
                && address.Scheme is "http" or "https",
            PostKind.Image or PostKind.Video => false,
            _ => !string.IsNullOrWhiteSpace(wish.Content)
        };
}
