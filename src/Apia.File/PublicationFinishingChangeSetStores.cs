using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given stores, each read under the guard once an interrupted publication of the change set is finished; each is
/// made with a change set whose Resume completes at once.
/// </summary>
public sealed class PublicationFinishingChangeSetStores(IChangeSetStores<IFileChangeSet> inner, IGuard guard) : IChangeSetStores<IFileChangeSet>
{
    public OneOf<IStore<T>, None> Store<T>(IFileChangeSet changeSet) =>
        inner.Store<T>(
            new ResumedFileChangeSet(changeSet)
        )
            .Match(
                store =>
                    OneOf<IStore<T>, None>.FromT0(
                        new PublicationFinishingStore<T>(changeSet, guard, store)
                    ),
                none => none
            );
}
