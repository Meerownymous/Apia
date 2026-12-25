using Apia.Kinds;

namespace Apia.Memory.Store;

/// <summary>The given stores, every read and write taking a turn of the guard.</summary>
public sealed class TurnTakingStores(IGuard guard, IStores inner) : IStores
{
    private readonly KeptKindValues turnTakingStores = new();

    public IStore<T> Store<T>() =>
        turnTakingStores.Value(
            (guard, inner),
            static parts =>
                new TurnTakingStore<T>(
                    parts.guard,
                    parts.inner.Store<T>()
                )
        );
}
