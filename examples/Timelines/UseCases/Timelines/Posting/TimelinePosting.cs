using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Posting;

/// <summary>Posts a place, a link or a text to a person's timeline.</summary>
public sealed class TimelinePosting(IMemorizing memorizing, Func<DateTime> now)
    : UseCaseEnvelope<TimelinePosting.Wish, OneOf<TimelinePosting.Posted, NoSuchTimeline, Unacceptable, Conflict>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var post = PostWithoutMedia(wish, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                TextFitsKind(wish),
                () => Refusal(wish)
            ).Then(async () =>
            {
                await branch.Save(post);
                return await branch.Commit() is { Value: Stale } ? new Conflict() : new Posted(post.PostId);
            });
    })
{
    /// <summary>Wish to post a place, a link or a text.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, PostKind Kind, string Text);

    /// <summary>Outcome: the post is in the timeline.</summary>
    public readonly record struct Posted(Guid PostId);

    private static Unacceptable Refusal(Wish wish) =>
        new($"A {wish.Kind} cannot be remembered from \"{wish.Text}\".");

    private static Post PostWithoutMedia(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, wish.Kind, wish.Text, now());

    private static bool TextFitsKind(Wish wish) =>
        wish.Kind == PostKind.Link
            ? Uri.TryCreate(wish.Text, UriKind.Absolute, out var address)
                && address.Scheme is "http" or "https"
            : !string.IsNullOrWhiteSpace(wish.Text);
}
