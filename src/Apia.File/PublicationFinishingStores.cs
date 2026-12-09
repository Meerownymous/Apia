using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given specialised stores, each one read only while the memory's staged files stand whole; each is made
/// with the staged files as already resumed, since its reads run inside the readers' turn.
/// </summary>
public sealed class PublicationFinishingStores(IStoresPerCommit<IStagedFiles> inner, IGuard guard) : IStoresPerCommit<IStagedFiles>
{
    public OneOf<IStore<T>, None> Store<T>(IStagedFiles staged) =>
        inner.Store<T>(
            new ResumedStagedFiles(staged)
        )
            .Match(
                store =>
                    OneOf<IStore<T>, None>.FromT0(
                        new PublicationFinishingStore<T>(staged, guard, store)
                    ),
                none => none
            );
}
