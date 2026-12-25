using OneOf;

namespace Apia.Memory.Store;

/// <summary>The given change staging stores, where every read and write waits for its turn at the guard.</summary>
public sealed class TurnTakingStagingStores<TChangeSet>(IGuard guard, IChangeStagingStores<TChangeSet> inner)
    : IChangeStagingStores<TChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(TChangeSet changeSet) =>
        inner.Store<T>(changeSet)
            .Match(
                store =>
                    OneOf<IStore<T>, None>.FromT0(
                        new TurnTakingStore<T>(guard, store)
                    ),
                none => none
            );
}
