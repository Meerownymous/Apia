using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings by the given identities, each kept from the first time it is asked for.</summary>
public sealed class KeyedStagings(IIdentities identities) : IStagings
{
    private readonly Dictionary<Type, object> stagings = new();
    private readonly List<Func<IStores, IStagedChanges>> storesAsChanges = new();
    private readonly List<Action<KeyedStagings>> copies = new();

    public IStaging<T> Staging<T>()
    {
        lock (stagings)
            return stagings.TryGetValue(typeof(T), out var staging) ? (IStaging<T>)staging : FirstStaging<T>();
    }

    public IStagedChanges Changes(IStores stores) =>
        new JoinedStagedChanges(
            storesAsChanges.Select(asChanges => asChanges(stores))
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
        storesAsChanges.Add(stores => staging.Changes(stores.Store<T>()));
        copies.Add(copy => copy.KeptStaging(staging.Snapshot()));
        return staging;
    }
}
