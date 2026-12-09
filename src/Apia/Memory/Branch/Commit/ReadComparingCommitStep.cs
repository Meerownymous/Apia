using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A commit step that compares every read of the branch before the given step writes, and answers Stale without
/// writing where one has moved; it suits a medium whose commits take turns, where no read moves in between.
/// </summary>
public sealed class ReadComparingCommitStep(IStores stores, ICommitStep inner)
    : CommitStepEnvelope(async staged =>
    {
        var changes = new StagedBranchChanges(
            staged.Changes(stores)
        );
        // Resolving every change first makes an unidentifiable entity throw before the comparison, as it does on
        // a medium that compares while it writes.
        changes.Resolution();
        var stale = await changes.StaleReads();
        return stale.Count > 0 ? new Stale(stale) : await inner.Outcome(staged);
    });
