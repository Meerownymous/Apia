using System.Linq.Expressions;
using Apia;
using Apia.Memory.Store;
using Marten;
using Marten.Schema;
using Marten.Storage;
using Npgsql;
using OneOf;

// Marten's own members take a notnull type. Saying so in this class's signature would make every
// caller say it too, all the way up through IStores and IVaults, so the border answers for
// itself here and the library above stays free of it.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>
/// The persistence of entities of type T inside one Marten session. A write reaches the session
/// immediately and the database when the session saves, which is what makes a commit one transaction.
/// <para>
/// A read reaches the type's own table in one query, the entity and the version it is stored at
/// together, and the versions of many ids come back in one query however many ids are asked about. The
/// table and its columns are the ones Marten's own mapping names, so a store told to lay its documents
/// out differently is read as it laid them out, and a type held per tenant answers for the session's
/// tenant alone.
/// </para>
/// </summary>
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

    /// <summary>
    /// The query these conditions narrow, every one of them handed to Marten to translate, so that a
    /// read filtered by a caller and by a scope at once is one statement the database answers.
    /// </summary>
    private static IQueryable<T> Narrowed(
        IQueryable<T> queried,
        IEnumerable<Expression<Func<T, bool>>> conditions)
        => conditions.Aggregate(queried, (narrowed, condition) => narrowed.Where(condition));

    /// <summary>
    /// The version every one of these ids is stored at, read from the type's own table in one query.
    /// The table, the version's column and the tenant's are the ones Marten's own mapping names, so a
    /// store told to lay its documents out differently is read as it laid them out, and a type held per
    /// tenant answers for the session's tenant alone.
    /// </summary>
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

    /// <summary>
    /// That statement with the id it asks about, and with the session's tenant where the type is held
    /// per tenant.
    /// </summary>
    private NpgsqlCommand Asked(string statement, IDocumentType mapping, Guid id)
    {
        var query = new NpgsqlCommand(statement);
        query.Parameters.AddWithValue("id", id);
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            query.Parameters.AddWithValue("tenant", session.TenantId);
        return query;
    }

    /// <summary>
    /// How Marten lays the documents of type T out: the table it holds them in and its columns, that
    /// table brought into existence first. A query written here reaches the table itself, where Marten's
    /// own loading would have created it on the way, and Marten answers the second ask from what it
    /// checked the first time.
    /// </summary>
    private async Task<IDocumentType> Mapping()
    {
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        return session.DocumentStore.Options.FindOrResolveDocumentType(typeof(T));
    }
}
