using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given stores, each read under the guard once an interrupted publication of the staged files is finished; each
/// is made with the staged files as already resumed.
/// </summary>
public sealed class PublicationFinishingTargetedStores(ITargetedStores<IStagedFiles> inner, IGuard guard) : ITargetedStores<IStagedFiles>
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
