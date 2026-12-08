using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given specialised stores, each one read only while the memory's publication stands whole; each is made in
/// the publication as already resumed, since its reads run inside the readers' turn.
/// </summary>
public sealed class PublishedStores(IStoresPerCommit<IPublication> inner, IGuard guard) : IStoresPerCommit<IPublication>
{
    public OneOf<IStore<T>, None> Store<T>(IPublication commit) =>
        inner.Store<T>(
            new ResumedPublication(commit)
        )
            .Match(
                store =>
                    OneOf<IStore<T>, None>.FromT0(
                        new PublishedStore<T>(commit, guard, store)
                    ),
                none => none
            );
}
