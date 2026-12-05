using System.Linq.Expressions;
using Apia;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Marten;
using OneOf;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>
/// Read access to the entities of type T held by Postgres, through a session per read; a type with a
/// specialised store is read through that store, made in the read's session.
/// </summary>
public sealed class PostgresVault<T>(IDocumentStore store, IStoresIn<IDocumentSession> stores) : IVault<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id)
    {
        await using var session = store.LightweightSession();
        return await stores.Store<T>(session).Match(
            specialised => new StoreVault<T>(specialised).Entity(id),
            _ => Loaded(session, id));
    }

    public async IAsyncEnumerable<T> All()
    {
        await using var session = store.LightweightSession();
        var entities = stores.Store<T>(session).Match(
            specialised => specialised.All(),
            _ => Queried(session.Query<T>()));
        await foreach (var entity in entities)
            yield return entity;
    }

    public async IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        await using var session = store.LightweightSession();
        var entities = stores.Store<T>(session).Match(
            specialised => specialised.Matching(conditions),
            _ => Queried(Narrowed(session.Query<T>(), conditions)));
        await foreach (var entity in entities)
            yield return entity;
    }

    /// <summary>The entity Marten loads under this id, or <see cref="NotFound"/>.</summary>
    private static async Task<OneOf<T, NotFound>> Loaded(IQuerySession session, Guid id)
    {
        var found = await session.LoadAsync<T>(id);
        return found is null
            ? new NotFound()
            : OneOf<T, NotFound>.FromT0(found);
    }

    /// <summary>Every entity the query finds, fetched in one statement.</summary>
    private static async IAsyncEnumerable<T> Queried(IQueryable<T> queried)
    {
        foreach (var entity in await queried.ToListAsync())
            yield return entity;
    }

    /// <summary>The query these conditions narrow, every one of them handed to Marten to translate.</summary>
    private static IQueryable<T> Narrowed(
        IQueryable<T> queried,
        IEnumerable<Expression<Func<T, bool>>> conditions)
        => conditions.Aggregate(queried, (narrowed, condition) => narrowed.Where(condition));
}
