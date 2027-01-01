using Apia;
using Apia.Memory.Branch;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using OneOf.Types;
using Timelines.UseCases.Timelines;
using Tonga;

namespace Timelines.Eluvion.UseCases.Timelines.Posting;

/// <summary>NoSuch if the branch has no timeline with the id in the wish.</summary>
public sealed class UnknownTimeline(IBranch branch)
    : CraftEnvelope<TimelinePosting.Wish, IOptional<OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>>(
        new ConditionalCraft<TimelinePosting.Wish, OneOf<Success, NoSuch<Guid>, Unacceptable, Conflict>>(
            wish =>
                branch.Entities<Timeline>()
                    .Entity(wish.TimelineId)
                    .Match(_ => false, missing => true),
            wish => new NoSuch<Guid>(wish.TimelineId)
        )
    );
