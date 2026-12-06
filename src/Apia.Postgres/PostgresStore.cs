using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using Marten;
using Marten.Schema;
using Marten.Storage;
using Npgsql;
using OneOf;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>
/// Entities of type T kept in one Marten session; reads stream row by row, and a commit asks the versions it
/// read in the batch of its writes, which sends one statement per thousand entities of a large commit.
/// </summary>
/// <remarks>
/// The identity agrees with the id member Marten is configured with for T.
/// </remarks>
public sealed class PostgresStore<T>(IDocumentSession session, IIdentity<T> identity) : IStore<T>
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

    public IAsyncEnumerable<T> All() => session.Query<T>().ToAsyncEnumerable();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => Narrowed(session.Query<T>(), conditions).ToAsyncEnumerable();

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(
        IReadOnlyCollection<Guid> ids, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        var mapping = await Mapping();
        var wanted = ids.Distinct().ToArray();
        return wanted.Length == 0
            ? await Queued(mapping, saved, removed)
            : await Answered(mapping, wanted, saved, removed);
    }

    /// <summary>
    /// No version, with the writes queued to go out in the next batch the session sends, the commit's last one
    /// at the latest.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, Guid>> Queued(
        IDocumentType mapping, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        await Write(mapping, saved, removed);
        return new Dictionary<Guid, Guid>();
    }

    /// <summary>
    /// The versions of the given ids, asked ahead of the writes in one batch, which so reads the versions the
    /// writes replace and carries whatever the session had queued before.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, Guid>> Answered(
        IDocumentType mapping, Guid[] ids, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        var versions = new Dictionary<Guid, Guid>();
        session.QueueOperation(new BatchedVersions(mapping, ids, versions));
        await Write(mapping, saved, removed);
        await session.SaveChangesAsync();
        return versions;
    }

    /// <summary>
    /// The saves and removals queued in the session's unit of work, inside the transaction the commit owns and
    /// commits only when every read holds.
    /// </summary>
    private async Task Write(IDocumentType mapping, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        if (saved.Count >= SetBased && await Plain(mapping))
            QueueUpserts(mapping, saved);
        else
            StoreEach(saved);
        foreach (var id in removed)
            session.Delete<T>(id);
    }

    /// <summary>
    /// From this many saves on, a write queues one statement per thousand entities: Marten's unit of work spends
    /// time quadratic in the documents one session stores, and sends one function call per document.
    /// </summary>
    private const int SetBased = 64;

    /// <summary>The entities a statement of upserts passes at once.</summary>
    private const int Chunk = 1000;

    /// <summary>The upsert signature Marten gives a type that keeps no column beyond its document.</summary>
    private const string PlainUpsert = "doc jsonb, docdotnettype character varying, docid uuid, docversion uuid";

    /// <summary>Each entity handed to the session, which queues one upsert per document.</summary>
    private void StoreEach(IEnumerable<T> saved)
    {
        foreach (var entity in saved)
            session.Store(entity);
    }

    /// <summary>
    /// The saves queued in the session's unit of work, each statement passing a thousand entities through Marten's
    /// own upsert function, so every column is written as Marten writes it.
    /// </summary>
    private void QueueUpserts(IDocumentType mapping, IReadOnlyCollection<T> saved)
    {
        foreach (var chunk in saved.Chunk(Chunk))
            session.QueueSqlCommand(
                $"select {mapping.UpsertFunction.QualifiedName}(u.doc, u.kind, u.id, u.version) "
                + "from unnest(?::jsonb[], ?::varchar[], ?::uuid[], ?::uuid[]) as u(doc, kind, id, version)",
                chunk.Select(entity => session.DocumentStore.Options.Serializer().ToJson(entity)).ToArray(),
                chunk.Select(TypeName).ToArray(),
                chunk.Select(identity.Of).ToArray(),
                chunk.Select(_ => Guid.NewGuid()).ToArray());
    }

    /// <summary>The name Marten records for the entity's type, empty where .NET gives the type none.</summary>
    private static string TypeName(T entity) => entity!.GetType().FullName ?? string.Empty;

    /// <summary>
    /// Whether the type's upsert function takes the document alone; a type held per tenant, or with duplicated
    /// fields, revisions or further metadata, is written through Marten's session.
    /// </summary>
    private async Task<bool> Plain(IDocumentType mapping)
    {
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            return false;
        var query = new NpgsqlCommand(
            "select pg_get_function_identity_arguments(p.oid) from pg_proc p "
            + "join pg_namespace n on n.oid = p.pronamespace where n.nspname = @schema and p.proname = @function");
        query.Parameters.AddWithValue("schema", mapping.UpsertFunction.Schema);
        query.Parameters.AddWithValue("function", mapping.UpsertFunction.Name);
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() && rows.GetString(0) == PlainUpsert;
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
