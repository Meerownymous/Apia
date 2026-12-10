using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The given store, read under the guard once an interrupted publication of the staged files is finished; All and
/// Matching let the guard go at their first entity.
/// </summary>
/// <remarks>
/// The given store takes the state it streams by its first entity, and it resumes nothing itself, since resuming
/// under the guard would wait for that guard.
/// </remarks>
public sealed class PublicationFinishingStore<T>(IStagedFiles staged, IGuard guard, IStore<T> inner) : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await staged.Resume();
        return await guard.Outcome(() => inner.Entity(id));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        await staged.Resume();
        return await guard.Outcome(() => inner.Versions(ids));
    }

    public IAsyncEnumerable<T> All() => Begun(inner.All());

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        Begun(
            inner.Matching(conditions)
        );

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read)
    {
        await staged.Resume();
        await inner.Write(saved, removed, read);
    }

    /// <summary>
    /// The stream, begun under the guard once the publication stands whole, and read on past its first entity after
    /// the guard is let go.
    /// </summary>
    private async IAsyncEnumerable<T> Begun(IAsyncEnumerable<T> streamed)
    {
        await staged.Resume();
        await using var reading = streamed.GetAsyncEnumerator();
        var more = await guard.Outcome(async () => await reading.MoveNextAsync());
        while (more)
        {
            yield return reading.Current;
            more = await reading.MoveNextAsync();
        }
    }
}
