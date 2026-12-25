using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Videos;

namespace Timelines.UseCases.Timelines.Deletion;

/// <summary>Deletes a timeline of a person, together with its posts and their tags.</summary>
// Images and videos are deleted too, unless a post in another timeline shows them.
public sealed class TimelineDeletion(IMemorizing memorizing)
    : UseCaseEnvelope<TimelineDeletion.Wish, OneOf<Deleted, NoSuchTimeline, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Then(async () =>
            {
                await branch.Delete<Timeline>(wish.TimelineId);
                await DeletePostsAndBelongings(branch, wish.TimelineId);
                return await branch.Commit() is { Value: Stale stale } ? stale : new Deleted(wish.TimelineId);
            });
    })
{
    /// <summary>A person's wish to forget one of their timelines with everything in it.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Deletes every post of the timeline and their tags.</summary>
    // Images and videos are deleted too, unless another post shows them.
    private static async Task DeletePostsAndBelongings(IBranch branch, Guid timelineId)
    {
        var posts = await Posts(branch.Recall(), timelineId);
        foreach (var post in posts)
            await branch.Delete<Post>(post.PostId);
        await DeleteTags(branch, posts);
        await DeleteUnshownBlobs(branch, posts);
    }

    /// <summary>Every post in the timeline.</summary>
    private static async Task<IReadOnlyCollection<Post>> Posts(IRecall recall, Guid timelineId) => await
        recall.Aggregate(
            new PostsByTimelineQuery(timelineId)
        ).ToListAsync();

    /// <summary>Deletes every tag on these posts.</summary>
    private static async Task DeleteTags(IBranch branch, IReadOnlyCollection<Post> posts)
    {
        await foreach (var tag in
            branch.Aggregate(
                new TagsByPostsQuery(
                    posts.Select(post => post.PostId)
                        .ToList()
                )
            )
        )
            await branch.Delete<Tag>(tag.TagId);
    }

    /// <summary>Deletes the images and videos of these posts that no other post shows.</summary>
    private static async Task DeleteUnshownBlobs(IBranch branch, IReadOnlyCollection<Post> posts)
    {
        // The posts are already deleted in the branch, so the query sees only the remaining ones.
        await foreach (var content in
            branch.Aggregate(
                new UnshownContentsQuery(posts)
            )
        )
            await (
                content.Kind == ContentKind.Image
                    ? branch.Delete<IBlob<Image>>(content.BlobId)
                    : branch.Delete<IBlob<Video>>(content.BlobId)
            );
    }
}
