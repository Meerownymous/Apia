using Apia.Sources;

namespace Apia.Memory.Store;

/// <summary>Stores that wait for their turn at the guard before each read and write.</summary>
public sealed class TurnTakingStores(IGuard guard, IStores inner) : IStores
{
    private readonly StickyObjectSource turnTakingStores = new();

    public IStore<T> Store<T>() =>
        turnTakingStores.Object(
            (guard, inner),
            static parts =>
                new TurnTakingStore<T>(
                    parts.guard,
                    parts.inner.Store<T>()
                )
        );
}
