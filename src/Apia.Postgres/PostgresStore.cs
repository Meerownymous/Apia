using System.Collections;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Entities;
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
/// Entities in the given Marten session, read row by row; a write is queued in the session.
/// </summary>
/// <remarks>The identity agrees with the id member Marten is configured with.</remarks>
public sealed class PostgresStore<T>(IDocumentSession session, IIdentity<T> identity) : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) =>
        // An id of all zeroes identifies nothing.
        id == Guid.Empty ? new NotFound(id) : await StoredEntity(id);

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        var wantedIds = ids.Distinct()
            .ToArray();
        return wantedIds.Length == 0
            ? new Dictionary<Guid, Guid>()
            : await Stored(wantedIds);
    }

    public IAsyncEnumerable<T> All() =>
        session.Query<T>()
            .OrderBySql("id")
            .ToAsyncEnumerable();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        Narrowed(session.Query<T>(), conditions)
            .OrderBySql("id")
            .ToAsyncEnumerable();

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads)
    {
        var mapping = await Mapping();
        // Queued ahead of the writes, the question reads the versions they replace, and goes out in their batch.
        if (new ReadIds(reads).Count > 0)
            session.QueueOperation(
                new ReadVerifyingOperation(mapping, reads)
            );
        // A removal in bulk alone stays within the subclass of a document hierarchy.
        var removesInBulk = removed.Count >= MIN_BULK_REMOVALS || removed.Count > 0 && mapping.DocumentType != typeof(T);
        var savesInBulk = saved.Count >= MIN_BULK_SAVES;
        // A statement in bulk locks its rows in an order of its own, so the stored rows are locked in id order ahead.
        if (savesInBulk || removesInBulk)
            QueueLocks(
                mapping,
                saved.Select(identity.Of)
                    .Concat(removed)
                    .ToArray()
            );
        if (savesInBulk)
            await QueueMany(mapping, saved);
        if (removesInBulk)
            QueueRemoval(removed.ToArray());
        QueueEach(savesInBulk ? [] : saved, removesInBulk ? [] : removed);
    }

    /// <summary>The least number of saves that go out in bulk.</summary>
    // Marten's unit of work spends time quadratic in the documents one session stores, and sends one call per document.
    private const int MIN_BULK_SAVES = 64;

    /// <summary>The largest number of entities in one statement.</summary>
    private const int MAX_SAVES_PER_STATEMENT = 1000;

    /// <summary>The least number of removals that go out in bulk.</summary>
    // Marten's session spends time quadratic in the documents it deletes one by one.
    private const int MIN_BULK_REMOVALS = 16;

    /// <summary>The upsert signature Marten gives a table that keeps no column beyond its document.</summary>
    private const string PLAIN_UPSERT_SIGNATURE = "doc jsonb, docdotnettype character varying, docid uuid, docversion uuid";

    /// <summary>Queues the saves.</summary>
    private async Task QueueMany(IDocumentType mapping, IReadOnlyCollection<T> saved)
    {
        // The upsert function reads every row back by a plan the connection keeps. A plan made while the table was small
        // scans it, so that n saves read n²/2 rows; it is dropped, and planned anew with scans ruled out.
        session.QueueSqlCommand("set local enable_seqscan = off");
        session.QueueSqlCommand("discard plans");
        if (await TakesDocumentAlone(mapping))
            QueueUpserts(mapping, saved);
        else
            QueueEach(saved, []);
        session.QueueSqlCommand("set local enable_seqscan to default");
    }

    /// <summary>
    /// Stores each entity in the session and deletes each id, in the order Postgres sorts their ids in: of two commits
    /// that write the same rows in one order, the later one waits for the earlier.
    /// </summary>
    private void QueueEach(IEnumerable<T> saved, IEnumerable<Guid> removed)
    {
        foreach (var change in
            saved.Select(entity => (Id: identity.Of(entity), Queue: (Action)(() => session.Store(entity))))
                .Concat(
                    removed.Select(id => (Id: id, Queue: (Action)(() => session.Delete<T>(id))))
                ).OrderBy(change => HexId(change.Id), StringComparer.Ordinal)
        )
            change.Queue();
    }

    /// <summary>Queues the lock of every stored row among the ids, row after row in the order Postgres sorts ids in.</summary>
    private void QueueLocks(IDocumentType mapping, Guid[] ids)
    {
        // Read through the key, the lock touches the rows it writes and no other.
        session.QueueSqlCommand("set local enable_seqscan = off");
        session.QueueSqlCommand(
            $"select count(*) from (select d.id from {mapping.TableName.QualifiedName} d where d.id = any(?) "
            + "order by d.id for update) locked",
            ids
        );
        session.QueueSqlCommand("set local enable_seqscan to default");
    }

    /// <summary>The id as hexadecimal text, which sorts ordinally as Postgres sorts uuids.</summary>
    private static string HexId(Guid id) => id.ToString("N");

    /// <summary>
    /// Queues one deletion of all the ids, which keeps to the tenant, the soft delete and the hierarchy Marten knows.
    /// </summary>
    private void QueueRemoval(Guid[] removed) =>
        session.DeleteWhere<T>(entity => entity!.MatchesSql("id = any(?)", removed));

    /// <summary>Queues the saves, many to a statement.</summary>
    private void QueueUpserts(IDocumentType mapping, IReadOnlyCollection<T> saved)
    {
        foreach (var chunk in
            saved.OrderBy(
                entity =>
                    HexId(
                        identity.Of(entity)
                    ),
                StringComparer.Ordinal
            ).Chunk(MAX_SAVES_PER_STATEMENT)
        )
            session.QueueOperation(
                new ChunkUpsertOperation(
                    mapping,
                    chunk.Select(entity =>
                        session.DocumentStore.Options.Serializer()
                            .ToJson(entity)
                    ).ToArray(),
                    chunk.Select(ClassName)
                        .ToArray(),
                    chunk.Select(identity.Of)
                        .ToArray()
                )
            );
    }

    /// <summary>The name Marten records for the entity, empty where .NET gives it none.</summary>
    private static string ClassName(T entity) => entity!.GetType().FullName ?? string.Empty;

    /// <summary>
    /// Whether the upsert function takes the document alone, as it does for a table without tenants or further
    /// columns.
    /// </summary>
    private async Task<bool> TakesDocumentAlone(IDocumentType mapping) =>
        mapping.TenancyStyle != TenancyStyle.Conjoined && await UpsertsTheDocumentAlone(mapping);

    /// <summary>Whether the upsert function the database holds takes the document alone.</summary>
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

    /// <summary>The query narrowed by every condition.</summary>
    private static IQueryable<T> Narrowed(
        IQueryable<T> entities,
        IEnumerable<Expression<Func<T, bool>>> conditions
    ) =>
        conditions.Aggregate(
            entities,
            (narrowed, condition) =>
                narrowed.Where(
                    new EnumComparingCondition(condition)
                        .Statement()
                )
        );

    /// <summary>
    /// The given condition, comparing an enum member with each value where it asks a collection to hold the member;
    /// Npgsql refuses an array of an enum.
    /// </summary>
    private sealed class EnumComparingCondition(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
        () =>
            Expression.Lambda<Func<T, bool>>(
                Compared(condition.Body),
                condition.Parameters
            )
    )
    {
        /// <summary>The piece with every containment of an enum member written as comparisons.</summary>
        private static Expression Compared(Expression piece) =>
            piece switch
            {
                UnaryExpression unary => unary.Update(
                    Compared(unary.Operand)
                ),
                BinaryExpression binary => binary.Update(
                    Compared(binary.Left),
                    binary.Conversion,
                    Compared(binary.Right)
                ),
                MethodCallExpression { Method.Name: "Contains", Arguments: [.., MemberExpression { Type.IsEnum: true } member] } call
                    when (call.Object ?? call.Arguments[0]) is ConstantExpression { Value: IEnumerable values }
                    => Comparisons(member, values),
                _ => piece
            };

        /// <summary>Whether the member equals any of the values; false where there are none.</summary>
        private static Expression Comparisons(MemberExpression member, IEnumerable values) =>
            values.Cast<object>()
                .Select(value => Comparison(member, value))
                .DefaultIfEmpty(
                    Expression.Constant(false)
                ).Aggregate(Expression.OrElse);

        /// <summary>Whether the member equals the value, both as the number beneath the enum, as C# writes it.</summary>
        private static Expression Comparison(MemberExpression member, object value) =>
            Expression.Equal(
                Expression.Convert(member, typeof(int)),
                Expression.Constant(
                    Convert.ToInt32(value)
                )
            );
    }

    /// <summary>The entity the database holds under the id.</summary>
    private async Task<OneOf<Versioned<T>, NotFound>> StoredEntity(Guid id)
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

    /// <summary>The version each id is stored at, for the session's tenant.</summary>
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

    /// <summary>The clause confining the query to the session's tenant, empty for documents held once.</summary>
    private static string Tenanted(IDocumentType mapping) =>
        mapping.TenancyStyle == TenancyStyle.Conjoined
            ? $" and d.{mapping.Metadata.TenantId.Name} = @tenant"
            : string.Empty;

    /// <summary>That statement with its id, plus the session's tenant for documents held per tenant.</summary>
    private NpgsqlCommand Asked(string statement, IDocumentType mapping, Guid id)
    {
        var query = new NpgsqlCommand(statement);
        query.Parameters.AddWithValue("id", id);
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            query.Parameters.AddWithValue("tenant", session.TenantId);
        return query;
    }

    /// <summary>How Marten lays out the documents, their table created first where it is missing.</summary>
    private async Task<IDocumentType> Mapping()
    {
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        return session.DocumentStore.Options.FindOrResolveDocumentType(typeof(T));
    }
}
