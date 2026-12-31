using Apia.Memory.Branch;
using Eluvion.Craft;
using OneOf;

namespace Apia.Eluvion;

/// <summary>Value after the commit of a branch, or Conflict if the commit is stale.</summary>
public sealed class CommittedBranch<T>(IBranch branch) : CraftEnvelope<T, OneOf<T, Conflict>>(value =>
    branch.Commit()
        .Match(
            _ => OneOf<T, Conflict>.FromT0(value),
            _ => new Conflict()
        )
);

/// <summary>Value after the commit of a branch, or Conflict if the commit is stale, beside one refusal.</summary>
public sealed class CommittedBranch<T, TRefusal>(IBranch branch) : CraftEnvelope<T, OneOf<T, TRefusal, Conflict>>(value =>
    branch.Commit()
        .Match(
            _ => OneOf<T, TRefusal, Conflict>.FromT0(value),
            _ => new Conflict()
        )
);

/// <summary>Value after the commit of a branch, or Conflict if the commit is stale, beside two refusals.</summary>
public sealed class CommittedBranch<T, TRefusal, TOtherRefusal>(IBranch branch)
    : CraftEnvelope<T, OneOf<T, TRefusal, TOtherRefusal, Conflict>>(value =>
        branch.Commit()
            .Match(
                _ => OneOf<T, TRefusal, TOtherRefusal, Conflict>.FromT0(value),
                _ => new Conflict()
            )
    );
