using System.Linq.Expressions;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>
/// A store reached only while holding a turn. A commit of the same memory holds that turn across every
/// type it writes, so a reader here waits for the whole commit and never sees half of one. What a
/// commit itself compares goes to the store underneath this one, because the commit already holds the
/// turn and would otherwise wait on itself.
/// <para>
/// A stream is settled while the turn is held rather than handed out to be pulled later, so that the
/// entities a caller receives are all from one moment.
/// </para>
/// </summary>
public sealed class QueuedStore<T>(IGuard guard, IStore<T> inner) : IStore<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) => guard.Outcome(() => inner.Entity(id));

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
        => guard.Outcome(() => inner.Versions(ids));

    public async IAsyncEnumerable<T> All()
    {
        foreach (var entity in await guard.Outcome(() => Settled(inner.All())))
            yield return entity;
    }

    public async IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        foreach (var entity in await guard.Outcome(() => Settled(inner.Matching(conditions))))
            yield return entity;
    }

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
        => guard.Outcome(async () =>
        {
            await inner.Write(saved, removed);
            return new Written();
        });

    private static async Task<IReadOnlyCollection<T>> Settled(IAsyncEnumerable<T> streamed)
    {
        var settled = new List<T>();
        await foreach (var entity in streamed)
            settled.Add(entity);
        return settled;
    }
}
