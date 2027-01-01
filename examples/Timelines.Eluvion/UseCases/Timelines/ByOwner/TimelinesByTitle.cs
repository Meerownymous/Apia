using Eluvion.Craft;
using Timelines.UseCases.Timelines;

namespace Timelines.Eluvion.UseCases.Timelines.ByOwner;

/// <summary>Titles and ids of the timelines, sorted by title.</summary>
public sealed class TimelinesByTitle() : CraftEnvelope<IReadOnlyList<Timeline>, IReadOnlyList<TimelinesByOwner.TitledTimeline>>(timelines =>
    timelines.OrderBy(timeline => timeline.Title)
        .ThenBy(timeline => timeline.TimelineId)
        .Select(timeline => new TimelinesByOwner.TitledTimeline(timeline.TimelineId, timeline.Title))
        .ToList()
);
