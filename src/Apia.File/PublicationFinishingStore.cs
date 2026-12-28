using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Store that finishes an interrupted publication before it reads or writes.</summary>
public sealed class PublicationFinishingStore<T>(IFileChangeSet changeSet, IGuard guard, IStore<T> inner)
    : StoreEnvelope<T>(
        async id =>
        {
            await changeSet.Resume();
            return await guard.Run(() => inner.Entity(id));
        },
        async ids =>
        {
            await changeSet.Resume();
            return await guard.Run(() => inner.Versions(ids));
        },
        () => StartedUnderGuard(changeSet, guard, inner.All()),
        conditions =>
            StartedUnderGuard(
                changeSet,
                guard,
                inner.Matching(conditions)
            ),
        async (saved, removed, reads) =>
        {
            await changeSet.Resume();
            await inner.Write(saved, removed, reads);
        }
    )
{
    private static async IAsyncEnumerable<T> StartedUnderGuard(IFileChangeSet changeSet, IGuard guard, IAsyncEnumerable<T> entities)
    {
        await changeSet.Resume();
        await using var enumerator = entities.GetAsyncEnumerator();
        var more = await guard.Run(async () => await enumerator.MoveNextAsync());
        while (more)
        {
            yield return enumerator.Current;
            more = await enumerator.MoveNextAsync();
        }
    }
}
