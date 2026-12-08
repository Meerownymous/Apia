using OneOf;

namespace Apia.Memory.Store;

/// <summary>Specialised stores that answer as the one given; a class that is a composition of it wears this envelope.</summary>
public abstract class StoresInEnvelope<TTransaction> : IStoresIn<TTransaction>
{
    private readonly IStoresIn<TTransaction> inner;

    /// <summary>The specialised stores that answer as the one given.</summary>
    public StoresInEnvelope(IStoresIn<TTransaction> inner) => this.inner = inner;

    public OneOf<IStore<T>, None> Store<T>(TTransaction transaction) => inner.Store<T>(transaction);
}
