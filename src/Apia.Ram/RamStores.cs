using System.Collections.Concurrent;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>The in-process stores of one memory, one per entity type, the commits of each type among them, all holding their writes back in one place.</summary>
public sealed class RamStores(IIdentities identities, IStagedWritings writings) : IStores
{
    private readonly ConcurrentDictionary<Type, object> stores = new();
    private readonly IIdentities known = identities.With(new TypeCommitId());

    public IStore<T> Store<T>() =>
        (IStore<T>)stores.GetOrAdd(
            typeof(T),
            _ =>
                new RamStore<T>(
                    new GivenIdentity<T>(known),
                    writings
                )
        );
}
