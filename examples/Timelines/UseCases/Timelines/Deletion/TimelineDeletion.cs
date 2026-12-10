using Apia;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;

namespace Timelines.UseCases.Timelines.Deletion;

/// <summary>Deletes a timeline of the person together with its posts, their tags and their photos.</summary>
public sealed class TimelineDeletion(IBranches branches)
    : UseCaseEnvelope<TimelineDeletion.Wish, OneOf<Deleted, NoSuchTimeline, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var known = await branch.Recall()
            .Entity<Timeline>(wish.TimelineId)
            .Match(_ => true, _ => false);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Then(async () =>
            {
                await branch.Delete<Timeline>(wish.TimelineId);
                await DeletePostsWithTagsAndPhotos(branch, wish.TimelineId);
                return await branch.Commit() is { Value: Stale stale } ? stale : new Deleted(wish.TimelineId);
            });
    })
{
    /// <summary>A person's wish to forget one of their timelines with everything in it.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Deletes every post of the timeline, every tag on them and their photos.</summary>
    private static async Task DeletePostsWithTagsAndPhotos(IBranch branch, Guid timelineId)
    {
        var postIds = await PostIds(branch.Recall(), timelineId);
        await DeletePostsWithPhotos(branch, postIds);
        await DeleteTags(branch, postIds);
    }

    /// <summary>The id of every post in the timeline.</summary>
    private static async Task<IReadOnlyCollection<Guid>> PostIds(IRecall recall, Guid timelineId) => await
        recall.Aggregate(
            new PostsByTimelineQuery(timelineId)
        )
            .Select(post => post.PostId)
            .ToListAsync();

    /// <summary>Deletes each of the posts with its photo.</summary>
    private static async Task DeletePostsWithPhotos(IBranch branch, IReadOnlyCollection<Guid> postIds)
    {
        foreach (var postId in postIds)
        {
            await branch.Delete<Post>(postId);
            await branch.Delete<AsBlob<Photo>>(postId);
        }
    }

    /// <summary>Deletes every tag on any of the posts.</summary>
    private static async Task DeleteTags(IBranch branch, IReadOnlyCollection<Guid> postIds)
    {
        await foreach (var tag in
            branch.Aggregate(
                new TagsByPostsQuery(postIds)
            )
        )
            await branch.Delete<Tag>(tag.TagId);
    }
}
