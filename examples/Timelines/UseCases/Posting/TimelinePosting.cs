using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Clock;
using Timelines.Entities;

namespace Timelines.UseCases.Posting;

/// <summary>Posts a place, a link or a text into a timeline of the person.</summary>
public sealed class TimelinePosting(IBranches branches, IClock clock)
    : UseCaseEnvelope<PostToTimeline, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async request =>
    {
        var branch = branches.Branch();
        if (!await Owns(branch.Recall(), request)) return new NoSuchTimeline(request.TimelineId);
        if (!Acceptable(request)) return Refusal(request);
        var post = NewPost(request, clock);
        await branch.Save(post);
        return await Committed(branch, post);
    })
{
    /// <summary>Whether the timeline the request names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, PostToTimeline request)
        => await recall.Vault<Timeline>().Entity(request.TimelineId)
            .Match(timeline => timeline.OwnerId == request.OwnerId, _ => false);

    /// <summary>Why the content of the request cannot be remembered.</summary>
    private static Unacceptable Refusal(PostToTimeline request)
        => new($"A {request.Kind} cannot be remembered from \"{request.Content}\".");

    /// <summary>The post the request asks for, posted at this moment.</summary>
    private static Post NewPost(PostToTimeline request, IClock clock)
        => new(Guid.NewGuid(), request.TimelineId, request.OwnerId, request.Kind, request.Content, clock.Moment());

    /// <summary>The post once the branch is committed, or Stale.</summary>
    private static async Task<OneOf<Post, NoSuchTimeline, Unacceptable, Stale>> Committed(IBranch branch, Post post)
        => await branch.Commit().Match(OneOf<Post, NoSuchTimeline, Unacceptable, Stale> (_) => post, stale => stale);

    /// <summary>Whether the content is what the kind remembers: a web address for a link, some words otherwise.</summary>
    private static bool Acceptable(PostToTimeline request)
        => request.Kind == PostKind.Link
            ? Uri.TryCreate(request.Content, UriKind.Absolute, out var address)
                && address.Scheme is "http" or "https"
            : !string.IsNullOrWhiteSpace(request.Content);
}
