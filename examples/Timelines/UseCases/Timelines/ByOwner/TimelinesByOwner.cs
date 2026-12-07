using Apia.Memory;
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

namespace Timelines.UseCases.Timelines.ByOwner;

/// <summary>Lists all timelines of a person, by title.</summary>
public sealed class TimelinesByOwner(IRecall recall) : UseCaseEnvelope<TimelinesByOwner.Wish, IReadOnlyList<Timeline>>(
    async wish =>
        ByTitle(
            await Owned(recall, wish.OwnerId)
        )
)
{
    /// <summary>A person's wish to see all their timelines.</summary>
    public sealed record Wish(Guid OwnerId);

    /// <summary>Every timeline of the person.</summary>
    private static async Task<IReadOnlyList<Timeline>> Owned(IRecall recall, Guid ownerId) => await
        recall.Vault<Timeline>()
            .Matching(timeline => timeline.OwnerId == ownerId)
            .ToListAsync();

    /// <summary>The timelines in the order of their titles.</summary>
    private static IReadOnlyList<Timeline> ByTitle(IReadOnlyList<Timeline> timelines) =>
        timelines.OrderBy(timeline => timeline.Title)
            .ThenBy(timeline => timeline.TimelineId)
            .ToList();
}
