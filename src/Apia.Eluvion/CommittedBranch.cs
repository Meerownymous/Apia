using Apia.Memory.Branch;
using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;

namespace Apia.Eluvion;

/// <summary>Value after the commit of a branch, or a Conflict with the reason if the commit is stale.</summary>
public sealed class CommittedBranch<T>(IBranch branch, string reason) : CraftEnvelope<T, OneOf<T, Conflict>>(value =>
    branch.Commit()
        .Match(
            _ => OneOf<T, Conflict>.FromT0(value),
            _ => new Conflict(reason)
        )
)
{
    /// <summary>Value after the commit, or a Conflict without a reason.</summary>
    public CommittedBranch(IBranch branch) : this(branch, "")
    {
    }
}
