using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// Read access to the entities of type T held by Postgres, through a session per read and the store the
/// memory keeps T in, a specialised one included; conditions reach that store whole.
/// </summary>
public sealed class PostgresEntities<T>(IDocumentStore store, IIdentities identities, IStoresPerCommit<IDocumentSession> stores)
    : IEntities<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id)
    {
        await using var session = store.LightweightSession();
        return await Entities(session)
            .Entity(id);
    }

    public async IAsyncEnumerable<T> All()
    {
        await using var session = store.LightweightSession();
        await foreach (var entity in
            Entities(session)
                .All()
        )
            yield return entity;
    }

    public async IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        await using var session = store.LightweightSession();
        await foreach (var entity in
            Entities(session)
                .Matching(conditions)
        )
            yield return entity;
    }

    /// <summary>The entities of type T over the store the session holds them in.</summary>
    private IEntities<T> Entities(IDocumentSession session) =>
        new StoredEntities<T>(
            new PostgresStores(session, identities, stores)
                .Store<T>()
        );
}
