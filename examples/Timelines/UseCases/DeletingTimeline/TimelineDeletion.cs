using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;
using Timelines.Query;

namespace Timelines.UseCases.DeletingTimeline;

/// <summary>Deletes a timeline of the person together with its posts and their tags.</summary>
public sealed class TimelineDeletion(IBranches branches)
    : UseCaseEnvelope<DeleteTimeline, OneOf<Deleted, NoSuchTimeline, Stale>>(async request =>
    {
        var branch = branches.Branch();
        var owns = await Owns(branch.Recall(), request);
        return !owns
            ? new NoSuchTimeline(request.TimelineId)
            : await branch.Delete<Timeline>(request.TimelineId)
                .Then(() => DeletePostsWithTags(branch, request.TimelineId))
                .Then(branch.Commit) is { Value: Stale stale }
                    ? stale
                    : new Deleted(request.TimelineId);
    })
{
    /// <summary>Whether the timeline the request names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, DeleteTimeline request) => await
        recall.Vault<Timeline>()
            .Entity(request.TimelineId)
            .Match(timeline => timeline.OwnerId == request.OwnerId, _ => false);

    /// <summary>Deletes every post of the timeline and every tag on them.</summary>
    private static async Task DeletePostsWithTags(IBranch branch, Guid timelineId)
    {
        var postIds = await PostIds(branch.Recall(), timelineId);
        await DeletePosts(branch, postIds);
        await DeleteTags(branch, postIds);
    }

    /// <summary>The id of every post in the timeline.</summary>
    private static async Task<IReadOnlyCollection<Guid>> PostIds(IRecall recall, Guid timelineId) => await
        recall.Aggregate(new TimelinePosts(timelineId)).Select(post => post.PostId).ToListAsync();

    /// <summary>Deletes each of the posts.</summary>
    private static async Task DeletePosts(IBranch branch, IReadOnlyCollection<Guid> postIds)
    {
        foreach (var postId in postIds)
            await branch.Delete<Post>(postId);
    }

    /// <summary>Deletes every tag on any of the posts.</summary>
    private static async Task DeleteTags(IBranch branch, IReadOnlyCollection<Guid> postIds)
    {
        await foreach (var tag in branch.Aggregate(new TagsOfPosts(postIds)))
            await branch.Delete<Tag>(tag.TagId);
    }
}
