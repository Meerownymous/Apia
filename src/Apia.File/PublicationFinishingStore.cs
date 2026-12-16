using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// The given store, which finishes an interrupted publication of its change set and then reads under the guard.
/// </summary>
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
    /// <summary>
    /// The stream, begun under the guard once the publication is whole and read on after the guard is let go.
    /// </summary>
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
