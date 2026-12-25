using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The given store, which finishes an interrupted publication before it reads or writes.</summary>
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
        () => Begun(changeSet, guard, inner.All()),
        conditions =>
            Begun(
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
    /// <summary>The stream, which starts under the guard and goes on after the guard is released.</summary>
    private static async IAsyncEnumerable<T> Begun(IFileChangeSet changeSet, IGuard guard, IAsyncEnumerable<T> entities)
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
