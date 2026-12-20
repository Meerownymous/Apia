using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Reposting;

/// <summary>Posts the images and videos of one of the person's posts into a timeline of the person, under a caption of its own.</summary>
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
                // The commit stands on the read of the source post: deleting it, which takes its blobs along when no
                // other post shows them, makes this commit stale.
                await branch.Save(post);
                // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
#pragma warning restore STRICT1022
            });
    })
{
    /// <summary>A person's wish to show what one of their posts shows in another of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, Guid PostId, string Caption);

    /// <summary>The post the wish asks for, showing the contents and posted at this moment.</summary>
    private static Post NewPost(Wish wish, PostContent[] contents, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, PostKind.Text, wish.Caption, now(), contents);
}
