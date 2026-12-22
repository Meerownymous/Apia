using System.Collections;
using System.Data;
using System.Data.Common;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Marten;
using Marten.Internal.Operations;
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

    /// <summary>The setting that has the rest of a transaction read through keys.</summary>
    private const string KEY_READS = "set local enable_seqscan = off; ";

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
        if (new ReadIds(reads).Count > 0)
            await Verify(session, mapping, reads);
        // A removal in bulk alone stays within the subclass of a document hierarchy.
        var removesInBulk = removed.Count >= MIN_BULK_REMOVALS || removed.Count > 0 && mapping.DocumentType != typeof(T);
        var savesInBulk = saved.Count >= MIN_BULK_SAVES;
        var restoresByUpsert = new IsRestoredByUpsert(session, mapping)
            .Holds();
        // A statement in bulk locks its rows in an order of its own, so the stored rows are locked in id order ahead.
        if (savesInBulk || removesInBulk)
            QueueLocks(
                session,
                mapping,
                saved.Select(identity.Of)
                    .Concat(removed)
                    .ToArray()
            );
        if (savesInBulk && restoresByUpsert)
            QueueUpserts(session, identity, saved, chunk => RestoringUpsert(session, identity, mapping, chunk));
        else if (savesInBulk)
            await QueueMany(session, identity, mapping, saved);
        if (removesInBulk)
            QueueRemoval(session, removed.ToArray());
        QueueEach(
            session,
            identity,
            savesInBulk ? [] : saved,
            removesInBulk ? [] : removed,
            restoresByUpsert
                ? entity =>
                    session.QueueOperation(
                        RestoringUpsert(session, identity, mapping, [entity])
                    )
                : entity => session.Store(entity)
        );
        // Marten's upsert leaves the mark of a deletion as it is. Queued behind it, the restoration reads the rows once
        // they are written. A read ahead of an insert has Postgres refuse commits that save entities of their own.
        if (saved.Count > 0
            && !restoresByUpsert
            && new KeepsDeletedRows(mapping)
                .Holds()
        )
            session.QueueOperation(
                new RowRestoringOperation(
                    mapping,
                    saved.Select(identity.Of)
                        .ToArray()
                )
            );
    }

    /// <summary>Queues the check of the reads, or makes it at once in a store with foreign keys.</summary>
    private static async Task Verify(IDocumentSession session, IDocumentType mapping, Reads reads)
    {
        // Marten sorts a batch over tables that refer to each other, its deletions first. A check in it would take a
        // removal of the same commit for a moved read.
        if (session.DocumentStore.Options.AllKnownDocumentTypes()
            .Any(known => known.ForeignKeys.Count > 0)
        )
            Refuse(
                reads,
                // A scan of a small table would lock all of it, as the settings of the batch come too late for this read.
                await Stored(
                    session,
                    mapping,
                    new ReadIds(reads)
                        .ToArray(),
                    KEY_READS
                )
            );
        else
            // Queued ahead of the writes, the question reads the versions they replace, and goes out in their batch.
            session.QueueOperation(
                new ReadVerifyingOperation(mapping, typeof(T), reads)
            );
    }

    /// <summary>Throws where the stored versions contradict a read.</summary>
    private static void Refuse(Reads reads, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new StaleIds(reads, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    /// <summary>The version each id is stored at.</summary>
    private static async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IDocumentSession session, Guid[] ids) =>
        ids.Length == 0
            ? new Dictionary<Guid, Guid>()
            : await Stored(
                session,
                await Mapping(session),
                ids,
                string.Empty
            );

    /// <summary>Queues the saves.</summary>
    private static async Task QueueMany(IDocumentSession session, IIdentity<T> identity, IDocumentType mapping, IReadOnlyCollection<T> saved)
    {
        // The upsert function reads every row back by a plan the connection keeps. A plan made while the table was small
        // scans it, so that n saves read n²/2 rows; it is dropped, and planned anew with scans ruled out. The commit rules
        // them out for its whole transaction, so the setting stays.
        session.QueueSqlCommand("set local enable_seqscan = off");
        session.QueueSqlCommand("discard plans");
        if (await IsFilledFromDocument(session, mapping))
            QueueUpserts(session, identity, saved, chunk => ChunkUpsert(session, identity, mapping, chunk));
        else
            QueueEach(session, identity, saved, [], entity => session.Store(entity));
    }

    /// <summary>
    /// Queues the save of each entity and the deletion of each id, in the order Postgres sorts their ids in.
    /// </summary>
    private static void QueueEach(
        IDocumentSession session, IIdentity<T> identity, IEnumerable<T> saved, IEnumerable<Guid> removed, Action<T> queueSave
    )
    {
        foreach (var change in
            saved.Select(entity => (Id: identity.Of(entity), Queue: (Action)(() => queueSave(entity))))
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
    private static void QueueUpserts(
        IDocumentSession session, IIdentity<T> identity, IReadOnlyCollection<T> saved, Func<T[], IStorageOperation> entitiesAsUpsert
    )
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
                entitiesAsUpsert(chunk)
            );
    }

    /// <summary>The upsert of the entities through Marten's own function.</summary>
    private static ChunkUpsertOperation ChunkUpsert(
        IDocumentSession session, IIdentity<T> identity, IDocumentType mapping, T[] saved
    ) =>
        new(
            mapping,
            Documents(session, saved),
            saved.Select(ClassName)
                .ToArray(),
            saved.Select(identity.Of)
                .ToArray()
        );

    /// <summary>The upsert of the entities that restores the soft deleted ones among them.</summary>
    private static RestoringUpsertOperation RestoringUpsert(
        IDocumentSession session, IIdentity<T> identity, IDocumentType mapping, T[] saved
    ) =>
        new(
            mapping,
            Documents(session, saved),
            saved.Select(ClassName)
                .ToArray(),
            saved.Select(entity => Alias(mapping, entity))
                .ToArray(),
            saved.Select(identity.Of)
                .ToArray()
        );

    /// <summary>The entities as Marten writes them.</summary>
    private static string[] Documents(IDocumentSession session, T[] saved) =>
        saved.Select(entity =>
            session.DocumentStore.Options.Serializer()
                .ToJson(entity)
        ).ToArray();

    /// <summary>The name of the entity's class in its hierarchy, empty where the table holds one class.</summary>
    // Marten records the class of each document, and a store is open to any entity, so the compiler allows for null.
#pragma warning disable STRICT1022, STRICT1024
    private static string Alias(IDocumentType mapping, T entity) =>
        mapping.IsHierarchy()
            ? mapping.AliasFor(entity!.GetType())
            : string.Empty;
#pragma warning restore STRICT1022, STRICT1024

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
            && new HasReadableMembers(mapping)
                .Holds()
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
                $"select d.data, d.{mapping.Metadata.Version.Name}{KindColumn(mapping)} "
                + $"from {mapping.TableName.QualifiedName} d where d.id = @id{Tenanted(mapping)}{FilterClauses(mapping)}",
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
                            StoredKind(mapping, rows),
                            rows,
                            0
                        ),
#pragma warning restore STRICT1021
                    rows.GetGuid(1)
                )
            )
            : new NotFound(id);
    }

    /// <summary>The column that names the kind of each document, empty where the table holds one kind.</summary>
    private static string KindColumn(IDocumentType mapping) =>
        mapping.IsHierarchy()
            ? $", d.{mapping.Metadata.DocumentType.Name}"
            : string.Empty;

    /// <summary>The kind the row was stored as.</summary>
    private static Type StoredKind(IDocumentType mapping, DbDataReader rows) =>
        mapping.IsHierarchy()
            ? mapping.TypeFor(
                rows.GetString(2)
            )
            : typeof(T);

    /// <summary>The version each id is stored at, for the session's tenant, read under the settings.</summary>
    private static async Task<IReadOnlyDictionary<Guid, Guid>> Stored(
        IDocumentSession session, IDocumentType mapping, Guid[] ids, string settings
    )
    {
        var query = new NpgsqlCommand(
            $"{settings}select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d "
            + $"where d.id = any(@ids){Tenanted(mapping)}{FilterClauses(mapping)}"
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

    /// <summary>The clauses that leave out what Marten's own queries leave out, tenants aside.</summary>
    private static string FilterClauses(IDocumentType mapping) =>
        string.Concat(
            new MartenFilterClauses(mapping, typeof(T))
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
