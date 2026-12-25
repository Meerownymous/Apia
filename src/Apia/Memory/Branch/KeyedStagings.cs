using Apia.Identity;
using Apia.Kinds;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings that are made on first use, one for each kind of entity.</summary>
public sealed class KeyedStagings(IIdentities identities) : IStagings
{
    private readonly KeptKindValues stagings = new();
    // How to get the changes and the copy of each staging, for these two are asked of all stagings together.
    private readonly Dictionary<Type, (StagingChanges Changes, StagingCopy Copy)> changesAndCopies = new();

    /// <summary>The function that gives the changes of one staging.</summary>
    private delegate IStagedChanges StagingChanges(IStores stores);

    /// <summary>The function that copies one staging into other stagings.</summary>
    private delegate void StagingCopy(KeyedStagings copy);

    public IStaging<T> Staging<T>()
    {
        // Every call holds this lock, so each staging is made once and noted once.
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

    /// <summary>The given staging, kept here.</summary>
    private IStaging<T> Kept<T>(IStaging<T> staging)
    {
        lock (changesAndCopies)
            return stagings.Value(
                (changesAndCopies, staging),
                static kept => Noted(kept.changesAndCopies, kept.staging)
            );
    }

    /// <summary>The given staging, once its changes and its copy are noted.</summary>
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
