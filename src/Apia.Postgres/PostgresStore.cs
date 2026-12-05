using System.Linq.Expressions;
using Apia;
using Apia.Memory.Store;
using Marten;
using Marten.Schema;
using Marten.Storage;
using Npgsql;
using OneOf;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>Entities of type T kept in one Marten session, saved together when the session commits.</summary>
public sealed class PostgresStore<T>(IDocumentSession session) : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        var mapping = await Mapping();
        await using var rows = await session.ExecuteReaderAsync(
            Asked(
                $"select d.data, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d "
                + $"where d.id = @id{Tenanted(mapping)}",
                mapping,
                id));
        return await rows.ReadAsync()
            ? OneOf<Versioned<T>, NotFound>.FromT0(
                new Versioned<T>(
                    session.DocumentStore.Options.Serializer().FromJson<T>(rows, 0),
                    rows.GetGuid(1)))
            : new NotFound();
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        var wanted = ids.Distinct().ToArray();
        return wanted.Length == 0
            ? new Dictionary<Guid, Guid>()
            : await Stored(wanted);
    }

    public async IAsyncEnumerable<T> All()
    {
        foreach (var entity in await session.Query<T>().ToListAsync())
            yield return entity;
    }

    public async IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        foreach (var entity in await Narrowed(session.Query<T>(), conditions).ToListAsync())
            yield return entity;
    }

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        foreach (var entity in saved)
            session.Store(entity);
        foreach (var id in removed)
            session.Delete<T>(id);
        return Task.CompletedTask;
    }

    /// <summary>The query narrowed by every condition, which Marten translates into one statement.</summary>
    private static IQueryable<T> Narrowed(
        IQueryable<T> queried,
        IEnumerable<Expression<Func<T, bool>>> conditions)
        => conditions.Aggregate(queried, (narrowed, condition) => narrowed.Where(condition));

    /// <summary>The version each id is stored at, for the session's tenant, asked in one query.</summary>
    private async Task<IReadOnlyDictionary<Guid, Guid>> Stored(Guid[] ids)
    {
        var mapping = await Mapping();
        var query = new NpgsqlCommand(
            $"select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d "
            + $"where d.id = any(@ids){Tenanted(mapping)}");
        query.Parameters.AddWithValue("ids", ids);
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            query.Parameters.AddWithValue("tenant", session.TenantId);
        var versions = new Dictionary<Guid, Guid>();
        await using var rows = await session.ExecuteReaderAsync(query);
        while (await rows.ReadAsync())
            versions[rows.GetGuid(0)] = rows.GetGuid(1);
        return versions;
    }

    /// <summary>The clause confining the query to the session's tenant, empty for a type held once.</summary>
    private static string Tenanted(IDocumentType mapping)
        => mapping.TenancyStyle == TenancyStyle.Conjoined
            ? $" and d.{mapping.Metadata.TenantId.Name} = @tenant"
            : string.Empty;

    /// <summary>That statement with its id, plus the session's tenant for a type held per tenant.</summary>
    private NpgsqlCommand Asked(string statement, IDocumentType mapping, Guid id)
    {
        var query = new NpgsqlCommand(statement);
        query.Parameters.AddWithValue("id", id);
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            query.Parameters.AddWithValue("tenant", session.TenantId);
        return query;
    }

    /// <summary>How Marten lays out the documents of type T, their table created first where it is missing.</summary>
    private async Task<IDocumentType> Mapping()
    {
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        return session.DocumentStore.Options.FindOrResolveDocumentType(typeof(T));
    }
}
