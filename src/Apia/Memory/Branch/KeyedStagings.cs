using Apia.Identity;
using Apia.Kinds;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings by the given identities, each kept from the first time it is asked for.</summary>
public sealed class KeyedStagings(IIdentities identities) : IStagings
{
    private readonly KeptKindValues stagings = new();
    // The changes and the copy of each kept staging, for both walk every staging in the order of its entity.
    private readonly Dictionary<Type, (StagingChanges Changes, StagingCopy Copy)> changesAndCopies = new();

    /// <summary>The changes of one kept staging against the stores.</summary>
    private delegate IStagedChanges StagingChanges(IStores stores);

    /// <summary>One kept staging, copied into the given stagings.</summary>
    private delegate void StagingCopy(KeyedStagings copy);

    public IStaging<T> Staging<T>()
    {
        // Every ask of the stagings holds this lock, so one factory runs at a time and notes the staging it keeps.
        lock (changesAndCopies)
            return stagings.Value(
                (identities, changesAndCopies),
                static parts =>
                    Noted(
                        parts.changesAndCopies,
                        new KeyedStaging<T>(
                            new IdVerifyingIdentity<T>(parts.identities)
                        )
                    )
            );
    }

    public IStagedChanges Changes(IStores stores) =>
        new JoinedStagedChanges(
            changesAndCopies.OrderBy(staged => staged.Key.FullName, StringComparer.Ordinal)
                .Select(staged => staged.Value.Changes(stores))
                .ToList()
        );

    public IStagings Snapshot()
    {
        var copy = new KeyedStagings(identities);
        lock (changesAndCopies)
            foreach (var staging in changesAndCopies.Values)
                staging.Copy(copy);
        return copy;
    }

    /// <summary>The given staging, kept.</summary>
    private IStaging<T> Kept<T>(IStaging<T> staging)
    {
        lock (changesAndCopies)
            return stagings.Value(
                (changesAndCopies, staging),
                static kept => Noted(kept.changesAndCopies, kept.staging)
            );
    }

    /// <summary>The given staging, its changes and its copy noted among the others.</summary>
    private static IStaging<T> Noted<T>(
        Dictionary<Type, (StagingChanges Changes, StagingCopy Copy)> noted,
        IStaging<T> staging
    )
    {
        noted[typeof(T)] =
        (
            stores => staging.Changes(stores.Store<T>()),
            copy => copy.Kept(staging.Snapshot())
        );
        return staging;
    }
}
