using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using Marten;
using Marten.Linq.MatchesSql;
using Marten.Schema;
using Marten.Storage;
using Npgsql;
using OneOf;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>
/// Entities of type T in one Marten session, which a write is queued in; reads stream row by row, a write asks the
/// reads it rests on in the batch it goes out in, and many entities take one statement per thousand saves and one for
/// their removals.
/// </summary>
/// <remarks>The identity agrees with the id member Marten is configured with for T.</remarks>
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
                id
            )
        );
        return await rows.ReadAsync()
            ? OneOf<Versioned<T>, NotFound>.FromT0(
                new Versioned<T>(
                    session.DocumentStore.Options.Serializer()
                        .FromJson<T>(rows, 0),
                    rows.GetGuid(1)
                )
            )
            : new NotFound(id);
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        var wanted = ids.Distinct()
            .ToArray();
        return wanted.Length == 0
            ? new Dictionary<Guid, Guid>()
            : await Stored(wanted);
    }

    public IAsyncEnumerable<T> All() =>
        session.Query<T>()
            .ToAsyncEnumerable();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        Narrowed(session.Query<T>(), conditions)
            .ToAsyncEnumerable();

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read)
    {
        var mapping = await Mapping();
        // Queued ahead of the writes, the question reads the versions they replace, and goes out in their batch.
        if (new ReadIds(read).Count > 0)
            session.QueueOperation(
                new ReadVerifyingOperation(mapping, read)
            );
        if (saved.Count >= MIN_BULK_SAVES)
            await QueueMany(mapping, saved);
        else
            StoreEach(saved);
        if (removed.Count >= MIN_BULK_REMOVALS || removed.Count > 0 && mapping.DocumentType != typeof(T))
            QueueRemoval(removed.ToArray());
        else
            RemoveEach(removed);
    }

    /// <summary>
    /// From this many saves on, a write queues one statement per thousand entities: Marten's unit of work spends
    /// time quadratic in the documents one session stores, and sends one function call per document.
    /// </summary>
    private const int MIN_BULK_SAVES = 64;

    /// <summary>The entities a statement of upserts passes at once.</summary>
    private const int MAX_SAVES_PER_STATEMENT = 1000;

    /// <summary>
    /// From this many removals on, a write queues one delete naming all of them: Marten's session spends time
    /// quadratic in the documents it deletes one by one. A subclass of a document hierarchy takes that delete
    /// from the first removal, since it alone confines the removal to the subclass.
    /// </summary>
    private const int MIN_BULK_REMOVALS = 16;

    /// <summary>The upsert signature Marten gives a type that keeps no column beyond its document.</summary>
    private const string PLAIN_UPSERT_SIGNATURE = "doc jsonb, docdotnettype character varying, docid uuid, docversion uuid";

    /// <summary>
    /// Many saves queued between the statements that make the upsert function find each row by its id. The
    /// function reads every row back, the connection keeps the plan of that read, and a plan made for a small
    /// table scans it: n saves then read n²/2 rows. Discarding the connection's plans has the read planned anew,
    /// with the sequential scan ruled out.
    /// </summary>
    private async Task QueueMany(IDocumentType mapping, IReadOnlyCollection<T> saved)
    {
        session.QueueSqlCommand("set local enable_seqscan = off");
        session.QueueSqlCommand("discard plans");
        if (await Plain(mapping))
            QueueUpserts(mapping, saved);
        else
            StoreEach(saved);
        session.QueueSqlCommand("set local enable_seqscan to default");
    }

    /// <summary>Each entity handed to the session, which queues one upsert per document.</summary>
    private void StoreEach(IEnumerable<T> saved)
    {
        foreach (var entity in saved)
            session.Store(entity);
    }

    /// <summary>Each id handed to the session, which queues one delete per document.</summary>
    private void RemoveEach(IEnumerable<Guid> removed)
    {
        foreach (var id in removed)
            session.Delete<T>(id);
    }

    /// <summary>
    /// One delete naming every id, queued as Marten's own deletion of T, so a tenant, a soft delete and a document
    /// hierarchy hold for it as Marten holds them.
    /// </summary>
    private void QueueRemoval(Guid[] removed) =>
        session.DeleteWhere<T>(entity => entity!.MatchesSql("id = any(?)", removed));

    /// <summary>The saves queued in the session's unit of work, one statement for each thousand entities.</summary>
    private void QueueUpserts(IDocumentType mapping, IReadOnlyCollection<T> saved)
    {
        foreach (var chunk in saved.Chunk(MAX_SAVES_PER_STATEMENT))
            session.QueueOperation(
                new ChunkUpsertOperation(
                    mapping,
                    chunk.Select(entity =>
                        session.DocumentStore.Options.Serializer()
                            .ToJson(entity)
                    )
                        .ToArray(),
                    chunk.Select(TypeName)
                        .ToArray(),
                    chunk.Select(identity.Of)
                        .ToArray()
                )
            );
    }

    /// <summary>The name Marten records for the entity's type, empty where .NET gives the type none.</summary>
    private static string TypeName(T entity) => entity!.GetType().FullName ?? string.Empty;

    /// <summary>
    /// Whether the type's upsert function takes the document alone; a type held per tenant, or with duplicated
    /// fields, revisions or further metadata, is written through Marten's session.
    /// </summary>
    private async Task<bool> Plain(IDocumentType mapping) =>
        mapping.TenancyStyle != TenancyStyle.Conjoined && await UpsertsTheDocumentAlone(mapping);

    /// <summary>Whether the upsert function the database holds for the type takes the document alone.</summary>
    private async Task<bool> UpsertsTheDocumentAlone(IDocumentType mapping)
    {
        var query = new NpgsqlCommand(
            "select pg_get_function_identity_arguments(p.oid) from pg_proc p "
            + "join pg_namespace n on n.oid = p.pronamespace where n.nspname = @schema and p.proname = @function"
        );
        query.Parameters.AddWithValue("schema", mapping.UpsertFunction.Schema);
        query.Parameters.AddWithValue("function", mapping.UpsertFunction.Name);
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() && rows.GetString(0) == PLAIN_UPSERT_SIGNATURE;
    }

    /// <summary>The query narrowed by every condition, which Marten translates into one statement.</summary>
    private static IQueryable<T> Narrowed(
        IQueryable<T> queried,
        IEnumerable<Expression<Func<T, bool>>> conditions
    ) =>
        conditions.Aggregate(queried, (narrowed, condition) => narrowed.Where(condition));

    /// <summary>The version each id is stored at, for the session's tenant, asked in one query.</summary>
    private async Task<IReadOnlyDictionary<Guid, Guid>> Stored(Guid[] ids)
    {
        var mapping = await Mapping();
        var query = new NpgsqlCommand(
            $"select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d "
            + $"where d.id = any(@ids){Tenanted(mapping)}"
        );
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
    private static string Tenanted(IDocumentType mapping) =>
        mapping.TenancyStyle == TenancyStyle.Conjoined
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
