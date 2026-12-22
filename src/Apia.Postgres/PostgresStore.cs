using System.Collections;
using System.Data.Common;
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

/// <summary>A store of entities in the given Marten session; a write is queued in the session.</summary>
public sealed class PostgresStore<T>(IDocumentSession session, IIdentity<T> identity)
    : StoreEnvelope<T>(
        // An id of all zeroes identifies nothing.
        async id => id == Guid.Empty ? new NotFound(id) : await StoredEntity(session, id),
        ids =>
            Versions(
                session,
                ids.Distinct()
                    .ToArray()
            ),
        () =>
            session.Query<T>()
                .OrderBySql("id")
                .ToAsyncEnumerable(),
        conditions =>
            Narrowed(session.Query<T>(), conditions)
                .OrderBySql("id")
                .ToAsyncEnumerable(),
        (saved, removed, reads) => Write(session, identity, saved, removed, reads)
    )
{
    /// <summary>The least number of saves that go out in bulk.</summary>
    // Marten's unit of work spends time quadratic in the documents one session stores, and sends one call per document.
    private const int MIN_BULK_SAVES = 64;

    /// <summary>The largest number of entities in one statement.</summary>
    private const int MAX_SAVES_PER_STATEMENT = 1000;

    /// <summary>The least number of removals that go out in bulk.</summary>
    // Marten's session spends time quadratic in the documents it deletes one by one.
    private const int MIN_BULK_REMOVALS = 16;

    /// <summary>The arguments Marten gives the upsert function of every table, in alphabetical order.</summary>
    private const string DOCUMENT_ARGUMENTS = "doc,docdotnettype,docid,docversion";

    /// <summary>Queues the saves and the removals in the session, resting on the reads.</summary>
    private static async Task Write(
        IDocumentSession session,
        IIdentity<T> identity,
        IReadOnlyCollection<T> saved,
        IReadOnlyCollection<Guid> removed,
        Reads reads
    )
    {
        var mapping = await Mapping(session);
        // Queued ahead of the writes, the question reads the versions they replace, and goes out in their batch.
        if (new ReadIds(reads).Count > 0)
            session.QueueOperation(
                new ReadVerifyingOperation(mapping, typeof(T), reads)
            );
        // A removal in bulk alone stays within the subclass of a document hierarchy.
        var removesInBulk = removed.Count >= MIN_BULK_REMOVALS || removed.Count > 0 && mapping.DocumentType != typeof(T);
        var savesInBulk = saved.Count >= MIN_BULK_SAVES;
        // A statement in bulk locks its rows in an order of its own, so the stored rows are locked in id order ahead.
        if (savesInBulk || removesInBulk)
            QueueLocks(
                session,
                mapping,
                saved.Select(identity.Of)
                    .Concat(removed)
                    .ToArray()
            );
        if (saved.Count > 0
            && new IsSoftDeleted(mapping)
                .Holds()
        )
            QueueRestoration(
                session,
                mapping,
                saved.Select(identity.Of)
                    .ToArray()
            );
        if (savesInBulk)
            await QueueMany(session, identity, mapping, saved);
        if (removesInBulk)
            QueueRemoval(session, removed.ToArray());
        QueueEach(session, identity, savesInBulk ? [] : saved, removesInBulk ? [] : removed);
    }

    /// <summary>The version each id is stored at.</summary>
    private static async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IDocumentSession session, Guid[] ids) =>
        ids.Length == 0
            ? new Dictionary<Guid, Guid>()
            : await Stored(session, ids);

    /// <summary>Queues the saves.</summary>
    private static async Task QueueMany(IDocumentSession session, IIdentity<T> identity, IDocumentType mapping, IReadOnlyCollection<T> saved)
    {
        // The upsert function reads every row back by a plan the connection keeps. A plan made while the table was small
        // scans it, so that n saves read n²/2 rows; it is dropped, and planned anew with scans ruled out. The commit rules
        // them out for its whole transaction, so the setting stays.
        session.QueueSqlCommand("set local enable_seqscan = off");
        session.QueueSqlCommand("discard plans");
        if (await IsFilledFromDocument(session, mapping))
            QueueUpserts(session, identity, mapping, saved);
        else
            QueueEach(session, identity, saved, []);
    }

    /// <summary>
    /// Stores each entity in the session and deletes each id, in the order Postgres sorts their ids in.
    /// </summary>
    private static void QueueEach(IDocumentSession session, IIdentity<T> identity, IEnumerable<T> saved, IEnumerable<Guid> removed)
    {
        foreach (var change in
            saved.Select(entity => (Id: identity.Of(entity), Queue: (Action)(() => session.Store(entity))))
                .Concat(
                    removed.Select(id => (Id: id, Queue: (Action)(() => session.Delete<T>(id))))
                ).OrderBy(change => HexId(change.Id), StringComparer.Ordinal)
        )
            change.Queue();
    }

    /// <summary>Queues the lock of every stored row among the ids, in the order Postgres sorts ids in.</summary>
    private static void QueueLocks(IDocumentSession session, IDocumentType mapping, Guid[] ids)
    {
        // Read through the key, the lock touches the rows it writes and no other.
        session.QueueSqlCommand("set local enable_seqscan = off");
        session.QueueOperation(
            new RowLockingOperation(mapping, ids)
        );
    }

    /// <summary>Queues the return of every soft deleted document among the ids, for the session's tenant.</summary>
    // Marten's upsert leaves the mark of a deletion as it is. Queued ahead of it, the return also brings the row back
    // from a partition of deleted rows, where the upsert would miss it.
    private static void QueueRestoration(IDocumentSession session, IDocumentType mapping, Guid[] ids) =>
        session.QueueSqlCommand(
            $"update {mapping.TableName.QualifiedName} d set {mapping.Metadata.IsSoftDeleted.Name} = false, "
            + $"{mapping.Metadata.SoftDeletedAt.Name} = null where d.id = any(?) and d.{mapping.Metadata.IsSoftDeleted.Name}"
            + (mapping.TenancyStyle == TenancyStyle.Conjoined ? $" and d.{mapping.Metadata.TenantId.Name} = ?" : string.Empty),
            mapping.TenancyStyle == TenancyStyle.Conjoined ? [ids, session.TenantId] : [ids]
        );

    /// <summary>The id as hexadecimal text, which sorts ordinally as Postgres sorts uuids.</summary>
    private static string HexId(Guid id) => id.ToString("N");

    /// <summary>
    /// Queues one deletion of all the ids, which keeps to the tenant, the soft delete and the hierarchy Marten knows.
    /// </summary>
    private static void QueueRemoval(IDocumentSession session, Guid[] removed) =>
        // Marten takes an object here, and a store is open to any entity, so the compiler allows for null.
#pragma warning disable STRICT1024
        session.DeleteWhere<T>(entity => entity!.MatchesSql("id = any(?)", removed));
#pragma warning restore STRICT1024

    /// <summary>Queues the saves, many to a statement.</summary>
    private static void QueueUpserts(IDocumentSession session, IIdentity<T> identity, IDocumentType mapping, IReadOnlyCollection<T> saved)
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
    // Marten records the class of each document, and a store is open to any entity, so the compiler allows for null.
#pragma warning disable STRICT1022, STRICT1024
    private static string ClassName(T entity) => ClassName(entity!.GetType().FullName);
#pragma warning restore STRICT1022, STRICT1024

    /// <summary>The full name of a class, empty where .NET gives it none.</summary>
    private static string ClassName(string? fullName) =>
        // System.Type answers null for the full name of a class it cannot name.
#pragma warning disable STRICT1016
        fullName == null ? string.Empty : fullName;
#pragma warning restore STRICT1016

    /// <summary>Whether the document alone fills every column of its table, as it does without tenants.</summary>
    private static async Task<bool> IsFilledFromDocument(IDocumentSession session, IDocumentType mapping) =>
        mapping.TenancyStyle != TenancyStyle.Conjoined
            && mapping.DuplicatedFields.All(field =>
                !field.OnlyForSearching
                    && new IsKeptInColumn(field.Members[^1])
                        .Holds()
            )
            && await UpsertsMembersAlone(session, mapping);

    /// <summary>Whether the upsert function the database holds takes the document and its members alone.</summary>
    private static async Task<bool> UpsertsMembersAlone(IDocumentSession session, IDocumentType mapping)
    {
        var query = new NpgsqlCommand(
            "select array_to_string(p.proargnames, ',') from pg_proc p "
            + "join pg_namespace n on n.oid = p.pronamespace where n.nspname = @schema and p.proname = @function"
        );
        query.Parameters.AddWithValue("schema", mapping.UpsertFunction.Schema);
        query.Parameters.AddWithValue("function", mapping.UpsertFunction.Name);
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync()
            && rows.GetString(0)
                .Split(',')
                .ToHashSet()
                .SetEquals(
                    DOCUMENT_ARGUMENTS.Split(',')
                        .Concat(
                            mapping.DuplicatedFields.Select(field => $"arg_{field.ColumnName}")
                        )
                );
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
    /// The given condition, comparing an enum member with each value where it asks a collection to hold the member.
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
            // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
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
                MethodCallExpression
                {
                    Method.Name: "Contains",
                    Object: ConstantExpression { Value: IEnumerable values },
                    Arguments: [.., MemberExpression { Type.IsEnum: true } member]
                } => Comparisons(member, values),
                MethodCallExpression
                {
                    Method: { Name: "Contains", IsStatic: true },
                    Arguments: [ConstantExpression { Value: IEnumerable values }, .., MemberExpression { Type.IsEnum: true } member]
                } => Comparisons(member, values),
                _ => piece
            };
#pragma warning restore STRICT1022

        /// <summary>Whether the member equals any of the values; false where there are none.</summary>
        private static Expression Comparisons(MemberExpression member, IEnumerable values) =>
            values.Cast<object>()
                .Select(value => Comparison(member, value))
                .DefaultIfEmpty(
                    Expression.Constant(false)
                ).Aggregate(Expression.OrElse);

        /// <summary>
        /// Whether the member equals the value, both as the number beneath the enum, as C# writes it.
        /// </summary>
        private static Expression Comparison(MemberExpression member, object value) =>
            Expression.Equal(
                Expression.Convert(member, typeof(int)),
                Expression.Constant(
                    Convert.ToInt32(value)
                )
            );
    }

    /// <summary>The entity the database holds under the id.</summary>
    private static async Task<OneOf<Versioned<T>, NotFound>> StoredEntity(IDocumentSession session, Guid id)
    {
        var mapping = await Mapping(session);
        await using var rows = await session.ExecuteReaderAsync(
            Asked(
                session,
                $"select d.data, d.{mapping.Metadata.Version.Name}{ClassColumn(mapping)} "
                + $"from {mapping.TableName.QualifiedName} d where d.id = @id{Tenanted(mapping)}{Visible(mapping)}",
                mapping,
                id
            )
        );
        return await rows.ReadAsync()
            ? OneOf<Versioned<T>, NotFound>.FromT0(
                new Versioned<T>(
                    // Marten reads a document of a class known at run time as an object.
#pragma warning disable STRICT1021
                    (T)session.DocumentStore.Options.Serializer()
                        .FromJson(
                            StoredClass(mapping, rows),
                            rows,
                            0
                        ),
#pragma warning restore STRICT1021
                    rows.GetGuid(1)
                )
            )
            : new NotFound(id);
    }

    /// <summary>The column that names the class of each document, empty where the table holds one class.</summary>
    private static string ClassColumn(IDocumentType mapping) =>
        mapping.IsHierarchy()
            ? $", d.{mapping.Metadata.DocumentType.Name}"
            : string.Empty;

    /// <summary>The class the row was stored as.</summary>
    private static Type StoredClass(IDocumentType mapping, DbDataReader rows) =>
        mapping.IsHierarchy()
            ? mapping.TypeFor(
                rows.GetString(2)
            )
            : typeof(T);

    /// <summary>The version each id is stored at, for the session's tenant.</summary>
    private static async Task<IReadOnlyDictionary<Guid, Guid>> Stored(IDocumentSession session, Guid[] ids)
    {
        var mapping = await Mapping(session);
        var query = new NpgsqlCommand(
            $"select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d "
            + $"where d.id = any(@ids){Tenanted(mapping)}{Visible(mapping)}"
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

    /// <summary>The clauses confining the query to the documents that Marten's own queries give.</summary>
    private static string Visible(IDocumentType mapping) =>
        string.Concat(
            new VisibilityClauses(mapping, typeof(T))
        );

    /// <summary>That statement with its id, plus the session's tenant for documents held per tenant.</summary>
    private static NpgsqlCommand Asked(IDocumentSession session, string statement, IDocumentType mapping, Guid id)
    {
        var query = new NpgsqlCommand(statement);
        query.Parameters.AddWithValue("id", id);
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            query.Parameters.AddWithValue("tenant", session.TenantId);
        return query;
    }

    /// <summary>How Marten lays out the documents, their table created first where it is missing.</summary>
    private static async Task<IDocumentType> Mapping(IDocumentSession session)
    {
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        return session.DocumentStore.Options.FindOrResolveDocumentType(typeof(T));
    }
}
