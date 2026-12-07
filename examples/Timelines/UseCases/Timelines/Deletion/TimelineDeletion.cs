using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;

namespace Timelines.UseCases.Timelines.Deletion;

/// <summary>Deletes a timeline of the person together with its posts and their tags.</summary>
public sealed class TimelineDeletion(IBranches branches)
    : UseCaseEnvelope<TimelineDeletion.Wish, OneOf<Deleted, NoSuchTimeline, Stale>>(async wish =>
    {
        var branch = branches.Branch();
        var owns = await Owns(branch.Recall(), wish);
        return !owns
            ? new NoSuchTimeline(wish.TimelineId)
            : await branch.Delete<Timeline>(wish.TimelineId)
                .Then(() => DeletePostsWithTags(branch, wish.TimelineId))
                .Then(branch.Commit) is { Value: Stale stale }
                    ? stale
                    : new Deleted(wish.TimelineId);
    })
{
    /// <summary>A person's wish to forget one of their timelines with everything in it.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId);

    /// <summary>Whether the timeline the wish names is one of the person's.</summary>
    private static async Task<bool> Owns(IRecall recall, Wish wish) => await
        recall.Vault<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => timeline.OwnerId == wish.OwnerId, _ => false);

    /// <summary>Deletes every post of the timeline and every tag on them.</summary>
    private static async Task DeletePostsWithTags(IBranch branch, Guid timelineId)
    {
        var postIds = await PostIds(branch.Recall(), timelineId);
        await DeletePosts(branch, postIds);
        await DeleteTags(branch, postIds);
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

    /// <summary>Deletes every tag on any of the posts.</summary>
    private static async Task DeleteTags(IBranch branch, IReadOnlyCollection<Guid> postIds)
    {
        await foreach (var tag in
            branch.Aggregate(
                new TagsOfPostsQuery(postIds)
            )
        )
            await branch.Delete<Tag>(tag.TagId);
    }
}
