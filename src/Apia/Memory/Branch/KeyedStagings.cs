using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings by the given identities, each kept from the first time it is asked for.</summary>
public sealed class KeyedStagings(IIdentities identities) : IStagings
{
    private readonly Dictionary<Type, object> touched = new();
    private readonly List<Func<IStores, IStagedChanges>> types = new();

    public IStaging<T> Staging<T>()
    {
        lock (touched)
            return touched.TryGetValue(typeof(T), out var staging) ? (IStaging<T>)staging : FirstStaging<T>();
    }

    public IStagedChanges Changes(IStores stores) =>
        new JoinedStagedChanges(
            types.Select(changes => changes(stores))
                .ToList()
        );

    /// <summary>An empty staging of the type, kept from now on.</summary>
    private IStaging<T> FirstStaging<T>()
    {
        var created = new KeyedStaging<T>(
            new IdVerifyingIdentity<T>(identities)
        );
        touched[typeof(T)] = created;
        types.Add(stores => created.Changes(stores.Store<T>()));
        return created;
    }
}
