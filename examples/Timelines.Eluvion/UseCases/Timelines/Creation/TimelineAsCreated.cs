using Eluvion.Craft;
using Timelines.UseCases.Timelines;

namespace Timelines.Eluvion.UseCases.Timelines.Creation;

/// <summary>Created, with the id of the timeline.</summary>
public sealed class TimelineAsCreated() : CraftEnvelope<Timeline, TimelineCreation.Created>(timeline =>
    new TimelineCreation.Created(timeline.TimelineId)
);
