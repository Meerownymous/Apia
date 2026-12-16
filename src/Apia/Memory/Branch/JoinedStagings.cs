using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The given stagings as one, entities staged among the first of them.</summary>
public sealed class JoinedStagings(IStagings first, IStagings second)
    : StagingsEnvelope(
        first,
        stores =>
            new JoinedStagedChanges(
                [
                    first.Changes(stores),
                    second.Changes(stores)
                ]
            ),
        () =>
            new JoinedStagings(
                first.Snapshot(),
                second.Snapshot()
            )
    );
