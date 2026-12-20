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

/// <summary>Deletes a timeline of the person together with its posts, their tags, and the images and videos that no other post shows.</summary>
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
                // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
                return await branch.Commit() is { Value: Stale stale } ? stale : new Deleted(wish.TimelineId);
#pragma warning restore STRICT1022
            });
    })
{
    /// <summary>A person's wish to forget one of their timelines with everything in it.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Deletes every post of the timeline, every tag on them, and the images and videos that no other post shows.</summary>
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

    /// <summary>Deletes every tag on any of the posts.</summary>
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

    /// <summary>Deletes the images and videos of the given posts that no post of the branch shows.</summary>
    private static async Task DeleteUnshownBlobs(IBranch branch, IReadOnlyCollection<Post> posts)
    {
        // The posts are deleted already, so the query finds the posts that stay.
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
