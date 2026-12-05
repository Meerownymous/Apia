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
/// Read access to the entities of type T held by Postgres, through a session per read; conditions are
/// translated into one statement by Marten.
/// </summary>
public sealed class PostgresVault<T>(IDocumentStore store) : IVault<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id)
    {
        await using var session = store.QuerySession();
        var found = await session.LoadAsync<T>(id);
        return found is null
            ? new NotFound()
            : OneOf<T, NotFound>.FromT0(found);
    }

    public async IAsyncEnumerable<T> All()
    {
        await using var session = store.QuerySession();
        foreach (var entity in await session.Query<T>().ToListAsync())
            yield return entity;
    }

    public async IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        await using var session = store.QuerySession();
        foreach (var entity in await Narrowed(session.Query<T>(), conditions).ToListAsync())
            yield return entity;
    }

    /// <summary>The query these conditions narrow, every one of them handed to Marten to translate.</summary>
    private static IQueryable<T> Narrowed(
        IQueryable<T> queried,
        IEnumerable<Expression<Func<T, bool>>> conditions)
        => conditions.Aggregate(queried, (narrowed, condition) => narrowed.Where(condition));
}
