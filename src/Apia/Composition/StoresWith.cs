using Apia.Memory.Store;
using OneOf;

namespace Apia.Composition;

/// <summary>The given specialised stores, extended by the store of one further entity type, made for each commit it is asked for.</summary>
public sealed class StoresWith<TCommit, TEntity>(
    IStoresPerCommit<TCommit> inner,
    Func<TCommit, IStore<TEntity>> store
)
    : IStoresPerCommit<TCommit>
{
    public OneOf<IStore<T>, None> Store<T>(TCommit commit) =>
        typeof(T) == typeof(TEntity)
            ? OneOf<IStore<T>, None>.FromT0(
                (IStore<T>)store(commit)
            )
            : inner.Store<T>(commit);
}
