using Apia;
using Apia.Memory;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using Timelines.UseCases.Timelines;
using Tonga;

namespace Timelines.Eluvion.UseCases.Posts.ByTimeline;

/// <summary>NoSuch if the recall has no timeline with the id in the wish.</summary>
public sealed class UnknownTimeline(IRecall recall)
    : CraftEnvelope<PostsByTimeline.Wish, IOptional<OneOf<IReadOnlyList<PostsByTimeline.LabelledPost>, NoSuch<Guid>>>>(
        new ConditionalCraft<PostsByTimeline.Wish, OneOf<IReadOnlyList<PostsByTimeline.LabelledPost>, NoSuch<Guid>>>(
            wish =>
                recall.Entities<Timeline>()
                    .Entity(wish.TimelineId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.TimelineId)
        )
    );
