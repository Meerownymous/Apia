using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using Tonga;

namespace Timelines.Eluvion.UseCases.Timelines.Creation;

/// <summary>Unacceptable if the wish has no title.</summary>
public sealed class UntitledTimeline()
    : CraftEnvelope<TimelineCreation.Wish, IOptional<OneOf<TimelineCreation.Created, Unacceptable, Conflict>>>(
        new ConditionalCraft<TimelineCreation.Wish, OneOf<TimelineCreation.Created, Unacceptable, Conflict>>(
            wish => string.IsNullOrWhiteSpace(wish.Title),
            _ => new Unacceptable("A timeline needs a title.")
        )
    );
