using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Posting;

/// <summary>Posts a place, a link or a text into a timeline of the person.</summary>
public sealed class TimelinePosting(IMemorizing memorizing, Func<DateTime> now)
    : UseCaseEnvelope<TimelinePosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var post = NewPost(wish, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                Acceptable(wish),
                () => Refusal(wish)
            ).Then(async () =>
            {
                await branch.Save(post);
                // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
#pragma warning restore STRICT1022
            });
    })
{
    /// <summary>A person's wish to remember a place, a link or a text in one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, PostKind Kind, string Text);

    /// <summary>Why the words of the wish cannot be remembered.</summary>
    private static Unacceptable Refusal(Wish wish) =>
        new($"A {wish.Kind} cannot be remembered from \"{wish.Text}\".");

    /// <summary>The post the wish asks for, showing nothing and posted at this moment.</summary>
    private static Post NewPost(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, wish.Kind, wish.Text, now());

    /// <summary>Whether the words are what the kind remembers: a web address for a link, some words for a place or a text.</summary>
    private static bool Acceptable(Wish wish) =>
        wish.Kind == PostKind.Link
            ? Uri.TryCreate(wish.Text, UriKind.Absolute, out var address)
                && address.Scheme is "http" or "https"
            : !string.IsNullOrWhiteSpace(wish.Text);
}
