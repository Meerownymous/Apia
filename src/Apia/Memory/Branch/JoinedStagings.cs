using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The given stagings as one, entities staged among the first of them.</summary>
public sealed class JoinedStagings(IStagings first, IStagings second) : IStagings
{
    public IStaging<T> Staging<T>() => first.Staging<T>();

    public IStagedChanges Changes(IStores stores) =>
        new JoinedStagedChanges(
            [
                first.Changes(stores),
                second.Changes(stores)
            ]
        );

    public IStagings Snapshot() =>
        new JoinedStagings(
            first.Snapshot(),
            second.Snapshot()
        );
}
