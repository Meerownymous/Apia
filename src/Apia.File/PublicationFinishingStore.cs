using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// A store whose reads see each publication of the memory's staged files whole: an interrupted one is finished first, and a read
/// runs beside other readers while no publication goes out. All and Matching hold the readers' turn until the
/// given store yields its first entity, so the given store takes the state it streams by then, and a commit
/// goes out while the rest streams. The given store resumes nothing itself, since a resume inside the readers'
/// turn would wait on that turn.
/// </summary>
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
    /// The stream, begun inside the readers' turn once the publication stands whole and read on past its first
    /// entity after the turn is let go.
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
