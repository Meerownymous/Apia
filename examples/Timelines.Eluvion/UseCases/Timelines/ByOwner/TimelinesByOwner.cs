using Apia.Memory;
using Eluvion.Seed;
using Eluvion.UseCase;

namespace Timelines.Eluvion.UseCases.Timelines.ByOwner;

/// <summary>All timelines of a person, sorted by title.</summary>
public sealed class TimelinesByOwner(IRecall recall)
    : UseCaseEnvelope<TimelinesByOwner.Wish, IReadOnlyList<TimelinesByOwner.TitledTimeline>>(seed =>
        seed
            .Craft(new OwnedTimelines(recall))
            .Craft(new TimelinesByTitle())
    )
{
    /// <summary>Wish to see all your own timelines.</summary>
    public sealed record Wish(Guid OwnerId);

    /// <summary>Title of a timeline, with its id.</summary>
    public sealed record TitledTimeline(Guid TimelineId, string Title);
}
