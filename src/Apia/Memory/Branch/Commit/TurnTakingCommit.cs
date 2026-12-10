using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>The given commit, taking a turn of the guard each time.</summary>
public sealed class TurnTakingCommit(IGuard guard, ICommit inner)
    : CommitEnvelope(staged =>
        guard.Outcome(() => inner.Outcome(staged))
    );
