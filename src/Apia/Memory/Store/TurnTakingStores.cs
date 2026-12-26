using Apia.Sources;

namespace Apia.Memory.Store;

/// <summary>Stores whose every read and write waits for its turn at the guard.</summary>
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
