using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The changes of a staging, waiting for the stores of a commit to hand it the store of type T.</summary>
public sealed class StagedChangesOverStores<T>(IStaging<T> staging)
    : ChangesOverStoresEnvelope(stores =>
        staging.Changes(stores.Store<T>())
    );
