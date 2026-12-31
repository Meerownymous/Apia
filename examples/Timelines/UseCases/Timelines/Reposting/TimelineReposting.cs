using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.Reposting;

/// <summary>Posts the images and videos of a post again, with a new caption, to a timeline of the same person.</summary>
public sealed class TimelineReposting(IMemorizing memorizing, Func<DateTime> now)
    : UseCaseEnvelope<TimelineReposting.Wish, OneOf<TimelineReposting.Posted, NoSuchTimeline, NoSuchPost, Unacceptable, Conflict>>(async (wish, answer) =>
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
                await branch.Save(post);
                return await branch.Commit() is { Value: Stale } ? new Conflict() : new Posted(post.PostId);
            });
    })
{
    /// <summary>Wish to post the images and videos of a post again.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, Guid PostId, string Caption);

    /// <summary>Outcome: the post is in the timeline.</summary>
    public readonly record struct Posted(Guid PostId);

    private static Post NewPost(Wish wish, PostContent[] contents, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, PostKind.Text, wish.Caption, now(), contents);
}
