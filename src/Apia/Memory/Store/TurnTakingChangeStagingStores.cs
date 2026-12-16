using OneOf;

namespace Apia.Memory.Store;

/// <summary>The given change staging stores, every read and write of theirs taking a turn of the guard.</summary>
public sealed class TurnTakingChangeStagingStores<TChangeSet>(IGuard guard, IChangeStagingStores<TChangeSet> inner)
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
