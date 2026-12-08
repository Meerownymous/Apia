using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given specialised stores, each one read only while the memory's publication stands whole; each is made in
/// the publication as already resumed, since its reads run inside the readers' turn.
/// </summary>
public sealed class PublishedStores(IStoresIn<IPublication> inner, IGuard guard) : IStoresIn<IPublication>
{
    public OneOf<IStore<T>, None> Store<T>(IPublication transaction) =>
        inner.Store<T>(
            new ResumedPublication(transaction)
        )
            .Match(
                store =>
                    OneOf<IStore<T>, None>.FromT0(
                        new PublishedStore<T>(transaction, guard, store)
                    ),
                none => none
            );
}
