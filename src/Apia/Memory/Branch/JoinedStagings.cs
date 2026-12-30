using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Two stagings as one, where new changes go into the first.</summary>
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
            ),
        kinds =>
            new JoinedStagings(
                first.SharedStagings(kinds),
                second.SharedStagings(kinds)
            )
    );
