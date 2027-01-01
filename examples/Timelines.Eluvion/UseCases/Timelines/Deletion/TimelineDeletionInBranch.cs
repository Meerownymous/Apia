using Apia.Memory.Branch;
using Eluvion.Effect;
using Timelines.UseCases.Timelines;

namespace Timelines.Eluvion.UseCases.Timelines.Deletion;

/// <summary>Effect that stages the timeline in the wish to be deleted.</summary>
public sealed class TimelineDeletionInBranch(IBranch branch) : EffectEnvelope<TimelineDeletion.Wish>(wish =>
    branch.Delete<Timeline>(wish.TimelineId)
);
