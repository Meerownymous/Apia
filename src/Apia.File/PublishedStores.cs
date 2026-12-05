using Apia;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>The given specialised stores, each one read only while the memory's publication stands whole.</summary>
public sealed class PublishedStores(IStoresIn<IPublication> inner, IGuard guard) : IStoresIn<IPublication>
{
    public OneOf<IStore<T>, None> Store<T>(IPublication transaction)
        => inner.Store<T>(transaction).Match<OneOf<IStore<T>, None>>(
            store => new PublishedStore<T>(transaction, guard, store),
            none => none);

    public bool Includes<T>() => inner.Includes<T>();
}
