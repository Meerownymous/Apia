using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Posting;

/// <summary>Posts a place, a link or a text into a timeline of the person.</summary>
public sealed class TimelinePosting(IBranches branches, Func<DateTime> now)
    : UseCaseEnvelope<TimelinePosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await Owns(branch.Recall(), wish);
        var post = NewPost(wish, now);
        return !owns
            ? new NoSuchTimeline(wish.TimelineId)
            : !Acceptable(wish)
                ? Refusal(wish)
                : await branch.Save(post)
                    .Then(branch.Commit) is { Value: Stale stale }
                        ? stale
                        : post;
    })
{
    /// <summary>A person's wish to remember a place, a link or a text in one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, PostKind Kind, string Content);

    /// <summary>Whether the timeline is the person's, read by id, so the commit protects the answer.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Entity<Timeline>(wish.TimelineId)
            .Match(timeline => timeline.OwnerId == wish.OwnerId, _ => false);

    /// <summary>Why the content of the wish cannot be remembered.</summary>
    private static Unacceptable Refusal(Wish wish) =>
        new($"A {wish.Kind} cannot be remembered from \"{wish.Content}\".");

    /// <summary>The post the wish asks for, posted at this moment.</summary>
    private static Post NewPost(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, wish.Kind, wish.Content, now());

    /// <summary>
    /// Whether the content is what the kind remembers: a web address for a link, some words for a place or a text.
    /// A photo comes with its picture, which <see cref="PhotoPosting.TimelinePhotoPosting"/> takes.
    /// </summary>
    private static bool Acceptable(Wish wish) =>
        wish.Kind switch
        {
            PostKind.Link => Uri.TryCreate(wish.Content, UriKind.Absolute, out var address)
                && address.Scheme is "http" or "https",
            PostKind.Photo => false,
            _ => !string.IsNullOrWhiteSpace(wish.Content)
        };
}
