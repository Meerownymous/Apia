using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Reposting;

/// <summary>Posts the images and videos of a post again, in a timeline of the same person with a new caption.</summary>
public sealed class TimelineReposting(IMemorizing memorizing, Func<DateTime> now)
    : UseCaseEnvelope<TimelineReposting.Wish, OneOf<Post, NoSuchTimeline, NoSuchPost, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var knownTimeline = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var foundPost = await branch.Recall()
            .Entities<Post>()
            .Entity(wish.PostId);
        var contents = foundPost.Match(post => post.Contents, _ => []);
        var post = NewPost(wish, contents, now);
        return await answer.Require(knownTimeline, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                foundPost.Match(post => true, _ => false),
                () => new NoSuchPost(wish.PostId)
            ).Require(
                contents.Length > 0,
                () => new Unacceptable("Only a post that shows an image or a video can be posted again.")
            ).Then(async () =>
            {
                // The commit depends on the read of the source post. If that post is deleted in the meantime, its
                // images and videos may be deleted with it, so this commit is Stale.
                await branch.Save(post);
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
            });
    })
{
    /// <summary>A person's wish to show the images and videos of one of their posts in a timeline again.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, Guid PostId, string Caption);

    /// <summary>The post that the wish asks for, with these images and videos, posted now.</summary>
    private static Post NewPost(Wish wish, PostContent[] contents, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, PostKind.Text, wish.Caption, now(), contents);
}
