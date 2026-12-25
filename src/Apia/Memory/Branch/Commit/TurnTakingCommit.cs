using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>The given commit, which waits for its turn at the guard.</summary>
public sealed class TurnTakingCommit(IGuard guard, ICommit inner)
    : CommitEnvelope(staged =>
        guard.Run(() => inner.Write(staged))
    );
