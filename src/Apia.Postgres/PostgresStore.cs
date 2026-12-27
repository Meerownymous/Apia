using System.Data;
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

// Marten accepts only notnull types. The warning is turned off here, so the library above does not need this
// constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>Store of entities in Marten's table, which queues its writes in the session.</summary>
public sealed class PostgresStore<T>(IDocumentSession session, IIdentity<T> identity, IColumnValues columnValues)
    : StoreEnvelope<T>(
        // An id of only zeroes belongs to no entity.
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
        (saved, removed, reads) => Write(session, identity, columnValues, saved, removed, reads)
    )
{
    /// <summary>Number of saves from which on they are written in bulk.</summary>
    // Marten sends one call per document, and its own work grows with the square of their number.
    private const int MIN_BULK_SAVES = 64;

    private const int MAX_SAVES_PER_STATEMENT = 1000;

    /// <summary>Number of removals from which on they are deleted in bulk.</summary>
    // Marten's time for single deletions grows with the square of their number.
    private const int MIN_BULK_REMOVALS = 16;

    /// <summary>Setting that makes the rest of a transaction read by key.</summary>
    private const string KEY_READS = "set local enable_seqscan = off; ";

    /// <summary>Store with column values of its own.</summary>
    // They are slow the first time. Stores of many sessions save faster if they share one CompiledColumnValues.
    public PostgresStore(IDocumentSession session, IIdentity<T> identity) : this(session, identity, new CompiledColumnValues()) { }

    /// <summary>Queues the saves, the removals and the check of the reads they depend on.</summary>
    private static async Task Write(
        IDocumentSession session,
        IIdentity<T> identity,
        IColumnValues columnValues,
        IReadOnlyCollection<T> saved,
        IReadOnlyCollection<Guid> removed,
        Reads reads
    )
    {
        var mapping = await Mapping(session);
        if (new ReadIds(reads).Count > 0)
            await Verify(session, mapping, reads);
        // Only a removal in bulk stays inside its subclass, if the documents have a hierarchy of classes.
        var removesInBulk = removed.Count >= MIN_BULK_REMOVALS || removed.Count > 0 && mapping.DocumentType != typeof(T);
        var savesInBulk = saved.Count >= MIN_BULK_SAVES;
        // A listener looks for documents among Marten's own operations. For plain documents in bulk, it never found
        // them there.
        var savesDirectly = (session.Listeners.Count == 0 || savesInBulk && IsPlain(mapping))
            && new IsUpsertedDirectly(mapping)
                .Holds();
        // A bulk statement locks rows in an order of its own, which can cause deadlocks. So the stored rows are locked
        // before, in the order of their ids.
        if (savesInBulk || removesInBulk)
            QueueLocks(
                session,
                mapping,
                saved.Select(identity.Of)
                    .Concat(removed)
                    .ToArray()
            );
        if (savesInBulk)
            QueueMany(session, identity, columnValues, mapping, saved, savesDirectly);
        if (removesInBulk)
            QueueRemoval(session, removed.ToArray());
        QueueEach(
            session,
            identity,
            savesInBulk ? [] : saved,
            removesInBulk ? [] : removed,
            savesDirectly
                ? entity =>
                    session.QueueOperation(
                        Upsert(identity, columnValues, mapping, [entity])
                    )
                : entity => session.Store(entity)
        );
        // Marten's upsert does not remove the mark of a deleted row, so an operation after it restores the row.
        // It has to come after the upsert: if it read before an insert, Postgres would refuse other commits that save
        // different entities.
        if (saved.Count > 0
            && !savesDirectly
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

    /// <summary>Queues the check of the reads, or runs it at once if the store has foreign keys.</summary>
    private static async Task Verify(IDocumentSession session, IDocumentType mapping, Reads reads)
    {
        // With foreign keys, Marten sorts the operations of a batch and puts deletions first. The check would then take
        // a removal of the same commit for a moved read.
        if (session.DocumentStore.Options.AllKnownDocumentTypes()
            .Any(known => known.ForeignKeys.Count > 0)
        )
            Refuse(
                reads,
                // Without this setting, reading a small table would lock all of it, for the settings of the batch come
                // too late here.
                await Stored(
                    session,
                    mapping,
                    new ReadIds(reads)
                        .ToArray(),
                    KEY_READS
                )
            );
        else
            // The check is queued before the writes, so it reads the versions that they replace, in the same batch.
            session.QueueOperation(new ReadVerifyingOperation(mapping, typeof(T), reads));
    }

    /// <summary>Throws if the stored versions differ from what was read.</summary>
    private static void Refuse(Reads reads, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new StaleIds(reads, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    /// <summary>Stored version of each id.</summary>
    private static async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IDocumentSession session, Guid[] ids) =>
        ids.Length == 0
            ? new Dictionary<Guid, Guid>()
            : await Stored(
                session,
                await Mapping(session),
                ids,
                string.Empty
            );

    /// <summary>Whether the table has only one class of documents and no tenants.</summary>
    private static bool IsPlain(IDocumentType mapping) =>
        mapping.TenancyStyle != TenancyStyle.Conjoined && !mapping.IsHierarchy();

    private static void QueueMany(
        IDocumentSession session,
        IIdentity<T> identity,
        IColumnValues columnValues,
        IDocumentType mapping,
        IReadOnlyCollection<T> saved,
        bool savesDirectly
    )
    {
        // To check rows, Marten's upsert function and Postgres's foreign keys use a plan that the connection keeps. If
        // the plan was made while the table was small, it reads the whole table for every row. So it is dropped, and
        // the new one reads by key.
        if (!savesDirectly || mapping.ForeignKeys.Count > 0)
            session.QueueSqlCommand("discard plans");
        if (savesDirectly)
            QueueUpserts(session, identity, columnValues, mapping, saved);
        else
            QueueEach(session, identity, saved, [], entity => session.Store(entity));
    }

    /// <summary>Queues each save and deletion on its own, in Postgres's order of ids.</summary>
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

    /// <summary>Queues a lock of the stored rows, in Postgres's order of ids.</summary>
    private static void QueueLocks(IDocumentSession session, IDocumentType mapping, Guid[] ids)
    {
        // Reading by key locks only the rows that are written.
        session.QueueSqlCommand("set local enable_seqscan = off");
        // The lock gives a row. If it were queued as plain SQL, the next operation would read that row as its own
        // result.
        session.QueueOperation(new RowLockingOperation(mapping, ids));
    }

    /// <summary>Id as hexadecimal text, which sorts as in Postgres.</summary>
    private static string HexId(Guid id) => id.ToString("N");

    /// <summary>Queues one deletion for all these ids.</summary>
    // Marten's own rules for tenants, soft deletes and subclasses apply.
    private static void QueueRemoval(IDocumentSession session, Guid[] removed) =>
        // Marten expects an object here and Apia allows any entity, so the compiler thinks that it may be null.
#pragma warning disable STRICT1024
        session.DeleteWhere<T>(entity => entity!.MatchesSql("id = any(?)", removed));
#pragma warning restore STRICT1024

    /// <summary>Queues the saves, with many entities in one statement.</summary>
    private static void QueueUpserts(IDocumentSession session, IIdentity<T> identity, IColumnValues columnValues, IDocumentType mapping, IReadOnlyCollection<T> saved)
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
                Upsert(identity, columnValues, mapping, chunk)
            );
    }

    /// <summary>Operation that saves these entities in one statement.</summary>
    private static DirectUpsertOperation Upsert(IIdentity<T> identity, IColumnValues columnValues, IDocumentType mapping, T[] saved) =>
        new(
            mapping,
            columnValues,
            saved.Cast<object>()
                .ToArray(),
            saved.Select(identity.Of)
                .ToArray()
        );

    /// <summary>Query, limited to the entities that satisfy every condition.</summary>
    private static IQueryable<T> Narrowed(
        IQueryable<T> entities,
        IEnumerable<Expression<Func<T, bool>>> conditions
    ) =>
        conditions.Aggregate(
            entities,
            (narrowed, condition) =>
                narrowed.Where(
                    new EnumComparingCondition<T>(condition)
                        .Statement()
                )
        );

    /// <summary>Stored entity with this id, or <see cref="NotFound"/>.</summary>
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
                    // Marten reads a document as an object if its class is known only at run time.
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

    /// <summary>Column with the class of each document, or empty if the table has only one class.</summary>
    private static string KindColumn(IDocumentType mapping) =>
        mapping.IsHierarchy()
            ? $", d.{mapping.Metadata.DocumentType.Name}"
            : string.Empty;

    /// <summary>Class this row was stored as.</summary>
    private static Type StoredKind(IDocumentType mapping, DbDataReader rows) =>
        mapping.IsHierarchy()
            ? mapping.TypeFor(
                rows.GetString(2)
            )
            : typeof(T);

    /// <summary>Stored version of each id for the tenant of the session, read with these settings.</summary>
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

    /// <summary>Clause that limits a query to the tenant of the session, or empty without tenants.</summary>
    private static string Tenanted(IDocumentType mapping) =>
        mapping.TenancyStyle == TenancyStyle.Conjoined
            ? $" and d.{mapping.Metadata.TenantId.Name} = @tenant"
            : string.Empty;

    /// <summary>Clauses that leave out the same rows as Marten's own queries, except for tenants.</summary>
    private static string FilterClauses(IDocumentType mapping) =>
        string.Concat(new MartenFilterClauses(mapping, typeof(T)));

    /// <summary>Command for this statement and id, with the tenant of the session if there are tenants.</summary>
    private static NpgsqlCommand Asked(IDocumentSession session, string statement, IDocumentType mapping, Guid id)
    {
        var query = new NpgsqlCommand(statement);
        query.Parameters.AddWithValue("id", id);
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            query.Parameters.AddWithValue("tenant", session.TenantId);
        return query;
    }

    /// <summary>Marten's mapping of the documents, whose table is created first if missing.</summary>
    private static async Task<IDocumentType> Mapping(IDocumentSession session)
    {
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        return session.DocumentStore.Options.FindOrResolveDocumentType(typeof(T));
    }
}
