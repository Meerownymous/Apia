using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Reposting;

/// <summary>Posts the image or the video of one of the person's posts into a timeline of the person, under a caption of its own.</summary>
public sealed class TimelineReposting(IBranches branches, Func<DateTime> now)
    : UseCaseEnvelope<TimelineReposting.Wish, OneOf<Post, NoSuchTimeline, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var knownTimeline = await branch.Recall()
            .Entity<Timeline>(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var foundPost = await branch.Recall()
            .Entity<Post>(wish.PostId);
        var blobId = foundPost.Match(post => post.BlobId, _ => Guid.Empty);
        var post = NewPost(
            wish,
            foundPost.Match(found => found.Kind, _ => PostKind.Text),
            blobId,
            now
        );
        return await answer.Require(knownTimeline, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                foundPost.Match(post => true, _ => false),
                () => new NoSuchPost(wish.PostId)
            )
            .Require(
                blobId != Guid.Empty,
                () => new Unacceptable("Only a post that shows an image or a video can be posted again.")
            )
            .Then(async () =>
            {
                // The commit stands on the read of the source post: deleting it, which takes its blob along when no
                // other post shows it, makes this commit stale.
                await branch.Save(post);
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
            });
    })
{
    /// <summary>A person's wish to show what one of their posts shows in another of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, Guid PostId, string Caption);

    /// <summary>The post the wish asks for, showing the blob and posted at this moment.</summary>
    private static Post NewPost(Wish wish, PostKind kind, Guid blobId, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, kind, wish.Caption, blobId, now());
}
