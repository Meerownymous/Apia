using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings by the given identities, each kept from the first time it is asked for.</summary>
public sealed class KeyedStagings(IIdentities identities) : IStagings
{
    private readonly Dictionary<Type, object> stagings = new();
    private readonly Dictionary<Type, Func<IStores, IStagedChanges>> storesAsChanges = new();
    private readonly List<StagingCopy> copies = new();

    /// <summary>One kept staging, copied into the given stagings.</summary>
    private delegate void StagingCopy(KeyedStagings copy);

    public IStaging<T> Staging<T>()
    {
        lock (stagings)
            return stagings.TryGetValue(typeof(T), out var staging) ? (IStaging<T>)staging : FirstStaging<T>();
    }

    public IStagedChanges Changes(IStores stores) =>
        new JoinedStagedChanges(
            storesAsChanges.OrderBy(staged => staged.Key.FullName, StringComparer.Ordinal)
                .Select(staged => staged.Value(stores))
                .ToList()
        );

    public IStagings Snapshot()
    {
        var copy = new KeyedStagings(identities);
        lock (stagings)
            foreach (var copied in copies)
                copied(copy);
        return copy;
    }

    /// <summary>An empty staging, kept.</summary>
    private IStaging<T> FirstStaging<T>() =>
        KeptStaging(
            new KeyedStaging<T>(
                new IdVerifyingIdentity<T>(identities)
            )
        );

    /// <summary>The given staging, kept.</summary>
    private IStaging<T> KeptStaging<T>(IStaging<T> staging)
    {
        stagings[typeof(T)] = staging;
        storesAsChanges.Add(typeof(T), stores => staging.Changes(stores.Store<T>()));
        copies.Add(copy => copy.KeptStaging(staging.Snapshot()));
        return staging;
    }
}
