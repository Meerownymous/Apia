using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Clock;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.UseCases.Timelines.Posting;

/// <summary>Posts a place, a link or a text into a timeline of the person.</summary>
public sealed class TimelinePosting(IBranches branches, IClock clock)
    : UseCaseEnvelope<TimelinePosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await Owns(branch.Recall(), wish);
        var post = NewPost(wish, clock);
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

    /// <summary>Whether the timeline the wish names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Vault<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => timeline.OwnerId == wish.OwnerId, _ => false);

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
