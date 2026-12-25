using Apia.Identity;
using Apia.Kinds;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>One staging for each kind of entity.</summary>
public sealed class KeyedStagings(IIdentities identities) : IStagings
{
    private readonly KeptKindValues stagings = new();
    // How to get the changes of each staging, copy it and share it, for these are asked of several stagings together.
    private readonly Dictionary<Type, (StagingChanges Changes, StagingTransfer Copy, StagingTransfer Share)> stagingFunctions = new();

    /// <summary>Gives the changes of one staging.</summary>
    private delegate IStagedChanges StagingChanges(IStores stores);

    /// <summary>Adds one staging to other stagings.</summary>
    private delegate void StagingTransfer(KeyedStagings target);

    public IStaging<T> Staging<T>()
    {
        // Every call holds this lock, so each staging is made once and noted once.
        lock (stagingFunctions)
            return stagings.Value(
                (identities, stagingFunctions),
                static parts =>
                    Noted(
                        parts.stagingFunctions,
                        new KeyedStaging<T>(
                            new IdVerifyingIdentity<T>(parts.identities)
                        )
                    )
            );
    }

    public IStagedChanges Changes(IStores stores) =>
        new JoinedStagedChanges(
            stagingFunctions.OrderBy(staged => staged.Key.FullName, StringComparer.Ordinal)
                .Select(staged => staged.Value.Changes(stores))
                .ToList()
        );

    public IStagings Snapshot()
    {
        var copy = new KeyedStagings(identities);
        lock (stagingFunctions)
            foreach (var staging in stagingFunctions.Values)
                staging.Copy(copy);
        return copy;
    }

    public IStagings SharedStagings(IReadOnlyCollection<Type> kinds)
    {
        var shared = new KeyedStagings(identities);
        lock (stagingFunctions)
            foreach (var (_, staging) in stagingFunctions.Where(staged => kinds.Contains(staged.Key)))
                staging.Share(shared);
        return shared;
    }

    /// <summary>Staging, now kept here.</summary>
    private IStaging<T> Kept<T>(IStaging<T> staging)
    {
        lock (stagingFunctions)
            return stagings.Value(
                (stagingFunctions, staging),
                static kept => Noted(kept.stagingFunctions, kept.staging)
            );
    }

    /// <summary>Staging, now noted.</summary>
    private static IStaging<T> Noted<T>(
        Dictionary<Type, (StagingChanges Changes, StagingTransfer Copy, StagingTransfer Share)> noted,
        IStaging<T> staging
    )
    {
        noted[typeof(T)] =
        (
            stores => staging.Changes(stores.Store<T>()),
            copy => copy.Kept(staging.Snapshot()),
            shared => shared.Kept(staging)
        );
        return staging;
    }
}
