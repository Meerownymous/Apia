using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.Entities;

namespace Timelines.UseCases.DeletingTimeline;

/// <summary>Deletes a timeline of the person together with its posts and their tags.</summary>
public sealed class TimelineDeletion(IBranches branches)
    : UseCaseEnvelope<DeleteTimeline, OneOf<Deleted, NoSuchTimeline, Stale>>(
        new AsUseCase<DeleteTimeline, OneOf<Deleted, NoSuchTimeline, Stale>>(async request =>
        {
            var branch = branches.Branch();
            return await (await branch.Recall().Vault<Timeline>().Entity(request.TimelineId))
                .Match(
                    timeline => timeline.OwnerId == request.OwnerId
                        ? Forgotten(branch, request.TimelineId)
                        : Unknown(request),
                    _ => Unknown(request)
                );
        })
    )
{
    private static async Task<OneOf<Deleted, NoSuchTimeline, Stale>> Forgotten(IBranch branch, Guid timelineId)
    {
        await branch.Delete<Timeline>(timelineId);
        var posts = await branch.Recall().Aggregate(new TimelinePosts(timelineId)).ToListAsync();
        foreach (var post in posts)
            await branch.Delete<Post>(post.PostId);
        await foreach (var tag in branch.Recall().Aggregate(new TagsOfPosts(posts.Select(post => post.PostId).ToList())))
            await branch.Delete<Tag>(tag.TagId);
        return (await branch.Commit()).Match<OneOf<Deleted, NoSuchTimeline, Stale>>(
            _ => new Deleted(timelineId),
            stale => stale
        );
    }

    private static Task<OneOf<Deleted, NoSuchTimeline, Stale>> Unknown(DeleteTimeline request)
        => Task.FromResult<OneOf<Deleted, NoSuchTimeline, Stale>>(new NoSuchTimeline(request.TimelineId));
}
