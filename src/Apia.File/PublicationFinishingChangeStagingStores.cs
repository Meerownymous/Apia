using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given change staging stores, each store finishing an interrupted publication of its change set before it
/// reads or writes.
/// </summary>
public sealed class PublicationFinishingChangeStagingStores(IChangeStagingStores<IFileChangeSet> inner, IGuard guard) : IChangeStagingStores<IFileChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(IFileChangeSet changeSet) =>
        inner.Store<T>(
            new ResumedFileChangeSet(changeSet)
        ).Match(
            store =>
                OneOf<IStore<T>, None>.FromT0(
                    new PublicationFinishingStore<T>(changeSet, guard, store)
                ),
            none => none
        );
}
