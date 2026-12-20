using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings by the given identities, each kept from the first time it is asked for.</summary>
public sealed class KeyedStagings(IIdentities identities) : IStagings
{
    private readonly Dictionary<Type, (object Staging, StagingChanges Changes, StagingCopy Copy)> stagings = new();

    /// <summary>The changes of one kept staging against the stores.</summary>
    private delegate IStagedChanges StagingChanges(IStores stores);

    /// <summary>One kept staging, copied into the given stagings.</summary>
    private delegate void StagingCopy(KeyedStagings copy);

    public IStaging<T> Staging<T>()
    {
        lock (stagings)
            // The map keeps one object for each entity, and C# has no type that ties the key to the value.
#pragma warning disable STRICT1021
            return stagings.TryGetValue(typeof(T), out var staging) ? (IStaging<T>)staging.Staging : FirstStaging<T>();
#pragma warning restore STRICT1021
    }

    public IStagedChanges Changes(IStores stores) =>
        new JoinedStagedChanges(
            stagings.OrderBy(staged => staged.Key.FullName, StringComparer.Ordinal)
                .Select(staged => staged.Value.Changes(stores))
                .ToList()
        );

    public IStagings Snapshot()
    {
        var copy = new KeyedStagings(identities);
        lock (stagings)
            foreach (var staging in stagings.Values)
                staging.Copy(copy);
        return copy;
    }

    /// <summary>An empty staging, kept.</summary>
    private IStaging<T> FirstStaging<T>() =>
        Kept(
            new KeyedStaging<T>(
                new IdVerifyingIdentity<T>(identities)
            )
        );

    /// <summary>The given staging, kept.</summary>
    private IStaging<T> Kept<T>(IStaging<T> staging)
    {
        stagings[typeof(T)] =
        (
            staging,
            stores => staging.Changes(stores.Store<T>()),
            copy => copy.Kept(staging.Snapshot())
        );
        return staging;
    }
}
