using Eluvion.Craft;
using Timelines.UseCases.Timelines;

namespace Timelines.Eluvion.UseCases.Timelines.Creation;

/// <summary>Timeline with a new id and the title in the wish.</summary>
public sealed class WishAsTimeline() : CraftEnvelope<TimelineCreation.Wish, Timeline>(wish =>
    new Timeline(Guid.NewGuid(), wish.OwnerId, wish.Title)
);
