using Apia.Memory.Branch;
using Eluvion.Craft;
using OneOf;
using Replycate;

namespace Apia.Eluvion;

/// <summary>Done after the commit of a branch, or the given Conflict if the commit is stale.</summary>
public sealed class CommittedBranch(IBranch branch, Conflict conflict) : CraftEnvelope<object, OneOf<Done, Conflict>>(_ =>
    branch.Commit()
        .Match(
            _ => OneOf<Done, Conflict>.FromT0(new Done()),
            _ => conflict
        )
);

/// <summary>Value after the commit of a branch, or the given Conflict if the commit is stale.</summary>
public sealed class CommittedBranch<T>(IBranch branch, Conflict conflict) : CraftEnvelope<T, OneOf<T, Conflict>>(value =>
    branch.Commit()
        .Match(
            _ => OneOf<T, Conflict>.FromT0(value),
            _ => conflict
        )
);
