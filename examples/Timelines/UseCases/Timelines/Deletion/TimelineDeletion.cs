using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Tags;

namespace Timelines.UseCases.Timelines.Deletion;

/// <summary>Deletes a timeline of the person together with its posts, their tags and their photos.</summary>
public sealed class TimelineDeletion(IBranches branches)
    : UseCaseEnvelope<TimelineDeletion.Wish, OneOf<Deleted, NoSuchTimeline, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await new TimelineOwnership(branch.Recall(), wish.OwnerId)
            .Includes(wish.TimelineId);
        return !owns
            ? new NoSuchTimeline(wish.TimelineId)
            : await branch.Delete<Timeline>(wish.TimelineId)
                .Then(() => DeletePostsWithTagsAndPhotos(branch, wish.TimelineId))
                .Then(branch.Commit) is { Value: Stale stale }
                    ? stale
                    : new Deleted(wish.TimelineId);
    })
{
    /// <summary>A person's wish to forget one of their timelines with everything in it.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Deletes every post of the timeline, every tag on them and their photos.</summary>
    private static async Task DeletePostsWithTagsAndPhotos(IBranch branch, Guid timelineId)
    {
        var postIds = await PostIds(branch.Recall(), timelineId);
        await DeletePosts(branch, postIds);
        await new TagsOfPostsDeletion(postIds)
            .Stage(branch);
        await new PhotosOfPostsDeletion(postIds)
            .Stage(branch);
    }

    /// <summary>The id of every post in the timeline.</summary>
    private static async Task<IReadOnlyCollection<Guid>> PostIds(IRecall recall, Guid timelineId) => await
        recall.Aggregate(
            new TimelinePostsQuery(timelineId)
        )
            .Select(post => post.PostId)
            .ToListAsync();

    /// <summary>Deletes each of the posts.</summary>
    private static async Task DeletePosts(IBranch branch, IReadOnlyCollection<Guid> postIds)
    {
        foreach (var postId in postIds)
            await branch.Delete<Post>(postId);
    }
}
