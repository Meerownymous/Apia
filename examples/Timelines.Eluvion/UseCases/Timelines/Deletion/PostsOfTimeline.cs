using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.SharedQueries;

namespace Timelines.Eluvion.UseCases.Timelines.Deletion;

/// <summary>Every post in the timeline of the wish.</summary>
public sealed class PostsOfTimeline(IBranch branch) : CraftEnvelope<TimelineDeletion.Wish, Post[]>(async (wish, cancel) =>
    await branch.Aggregate(new PostsByTimelineQuery(wish.TimelineId))
        .ToArrayAsync(cancel)
);
