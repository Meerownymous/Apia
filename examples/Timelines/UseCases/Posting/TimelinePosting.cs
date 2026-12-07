using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Clock;
using Timelines.Entities;

namespace Timelines.UseCases.Posting;

/// <summary>Posts a place, a link or a text into a timeline of the person.</summary>
public sealed class TimelinePosting(IBranches branches, IClock clock)
    : UseCaseEnvelope<PostToTimeline, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(
        new AsUseCase<PostToTimeline, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async request =>
        {
            var branch = branches.Branch();
            return await (await branch.Recall().Vault<Timeline>().Entity(request.TimelineId))
                .Match(
                    timeline => timeline.OwnerId == request.OwnerId
                        ? Posted(branch, clock, request)
                        : Unknown(request),
                    _ => Unknown(request)
                );
        })
    )
{
    private static Task<OneOf<Post, NoSuchTimeline, Unacceptable, Stale>> Posted(
        IBranch branch,
        IClock clock,
        PostToTimeline request
    )
        => Acceptable(request)
            ? Saved(
                branch,
                new Post(
                    Guid.NewGuid(), request.TimelineId, request.OwnerId, request.Kind, request.Content, clock.Moment()
                )
            )
            : Task.FromResult<OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(
                new Unacceptable($"A {request.Kind} cannot be remembered from \"{request.Content}\".")
            );

    private static async Task<OneOf<Post, NoSuchTimeline, Unacceptable, Stale>> Saved(IBranch branch, Post post)
    {
        await branch.Save(post);
        return (await branch.Commit()).Match<OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(
            _ => post,
            stale => stale
        );
    }

    private static Task<OneOf<Post, NoSuchTimeline, Unacceptable, Stale>> Unknown(PostToTimeline request)
        => Task.FromResult<OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(
            new NoSuchTimeline(request.TimelineId)
        );

    /// <summary>Whether the content is what the kind remembers: a web address for a link, some words otherwise.</summary>
    private static bool Acceptable(PostToTimeline request)
        => request.Kind == PostKind.Link
            ? Uri.TryCreate(request.Content, UriKind.Absolute, out var address)
                && address.Scheme is "http" or "https"
            : !string.IsNullOrWhiteSpace(request.Content);
}
