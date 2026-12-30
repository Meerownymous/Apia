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

// Marten only accepts notnull types. The warning is turned off here, so the library above doesn't need this constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>Store that keeps entities in Marten's table and queues its writes in the session.</summary>
public sealed class PostgresStore<T>(IDocumentSession session, IIdentity<T> identity, IColumnValues columnValues)
    : StoreEnvelope<T>(
        async id => id == Guid.Empty ? new NotFound(id) : await EntityOrNotFound(session, id),
        ids =>
            VersionsOfIds(
                session,
                ids.Distinct()
                    .ToArray()
            ),
        () =>
            session.Query<T>()
                .OrderBySql("id")
                .ToAsyncEnumerable(),
        conditions =>
            FilteredByConditions(session.Query<T>(), conditions)
                .OrderBySql("id")
                .ToAsyncEnumerable(),
        (saved, removed, reads) => QueueWrite(session, identity, columnValues, saved, removed, reads)
    )
{
    private const int MIN_BULK_SAVES = 64;

    private const int MAX_SAVES_PER_STATEMENT = 1000;

    private const int MIN_BULK_REMOVALS = 16;

    private const string AVOID_LOCKING_WHOLE_TABLE = "set local enable_seqscan = off; ";

    /// <summary>Store with its own column values.</summary>
    // They are slow for the first entities. If you have stores in many sessions, they save faster when they share one
    // CompiledColumnValues.
    public PostgresStore(IDocumentSession session, IIdentity<T> identity) : this(session, identity, new CompiledColumnValues()) { }

    private static async Task QueueWrite(
        IDocumentSession session,
        IIdentity<T> identity,
        IColumnValues columnValues,
        IReadOnlyCollection<T> saved,
        IReadOnlyCollection<Guid> removed,
        Reads reads
    )
    {
        var mapping = await MappingWithTable(session);
        if (new ReadIds(reads).Count > 0)
            await VerifyOrQueueReads(session, mapping, reads);
        var removesInBulk = removed.Count >= MIN_BULK_REMOVALS || removed.Count > 0 && mapping.DocumentType != typeof(T);
        var savesInBulk = saved.Count >= MIN_BULK_SAVES;
        var savesDirectly = (session.Listeners.Count == 0 || savesInBulk && HasOneClassUntenanted(mapping))
            && new IsUpsertedDirectly(mapping)
                .Holds();
        if (savesInBulk || removesInBulk)
            QueueLocksAgainstDeadlock(
                session,
                mapping,
                saved.Select(identity.Of)
                    .Concat(removed)
                    .ToArray()
            );
        if (savesInBulk)
            QueueMany(session, identity, columnValues, mapping, saved, savesDirectly);
        if (removesInBulk)
            QueueRemoval<T>(session, removed.ToArray());
        QueueEachById(
            session,
            identity,
            savesInBulk ? [] : saved,
            removesInBulk ? [] : removed,
            savesDirectly
                ? entity =>
                    session.QueueOperation(
                        BatchUpsert(identity, columnValues, mapping, [entity])
                    )
                : entity => session.Store(entity)
        );
        if (saved.Count > 0
            && !savesDirectly
            && new KeepsDeletedRows(mapping)
                .Holds()
        )
            RestoreRowsAfterUpserts(
                session,
                mapping,
                saved.Select(identity.Of)
                    .ToArray()
            );
    }

    private static void RestoreRowsAfterUpserts(IDocumentSession session, IDocumentType mapping, Guid[] ids) =>
        session.QueueOperation(new RowRestoringOperation(mapping, ids));

    private static async Task VerifyOrQueueReads(IDocumentSession session, IDocumentType mapping, Reads reads)
    {
        if (PutsDeletionsFirst(session))
            ThrowIfStale(
                reads,
                await VersionsOfTenant(
                    session,
                    mapping,
                    new ReadIds(reads)
                        .ToArray(),
                    AVOID_LOCKING_WHOLE_TABLE
                )
            );
        else
            session.QueueOperation(new ReadVerifyingOperation(mapping, typeof(T), reads));
    }

    private static bool PutsDeletionsFirst(IDocumentSession session) =>
        session.DocumentStore.Options.AllKnownDocumentTypes()
            .Any(known => known.ForeignKeys.Count > 0);

    private static void ThrowIfStale(Reads reads, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new StaleIds(reads, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    private static async Task<IReadOnlyDictionary<Guid, Guid>> VersionsOfIds(IDocumentSession session, Guid[] ids)
    {
        IReadOnlyDictionary<Guid, Guid> versions = new Dictionary<Guid, Guid>();
        if (ids.Length > 0)
        {
            var mapping = await MappingWithTable(session);
            versions = await VersionsOfTenant(session, mapping, ids, string.Empty);
        }
        return versions;
    }

    private static bool HasOneClassUntenanted(IDocumentType mapping) =>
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
        if (!savesDirectly || mapping.ForeignKeys.Count > 0)
            DiscardSmallTablePlans(session);
        if (savesDirectly)
            QueueUpserts(session, identity, columnValues, mapping, saved);
        else
            QueueEachById(session, identity, saved, [], entity => session.Store(entity));
    }

    private static void DiscardSmallTablePlans(IDocumentSession session) => session.QueueSqlCommand("discard plans");

    private static void QueueEachById(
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

    private static void QueueLocksAgainstDeadlock(IDocumentSession session, IDocumentType mapping, Guid[] ids)
    {
        session.QueueSqlCommand("set local enable_seqscan = off");
        session.QueueOperation(new RowLockingOperation(mapping, ids));
    }

    private static string HexId(Guid id) =>
        id.ToString("N");

    private static void QueueRemoval<TDocument>(IDocumentSession session, Guid[] removed)
        where TDocument : notnull =>
        session.DeleteWhere<TDocument>(entity => entity.MatchesSql("id = any(?)", removed));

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
                BatchUpsert(identity, columnValues, mapping, chunk)
            );
    }

    private static DirectUpsertOperation BatchUpsert(IIdentity<T> identity, IColumnValues columnValues, IDocumentType mapping, T[] saved) =>
        new(
            mapping,
            columnValues,
            saved.Cast<object>()
                .ToArray(),
            saved.Select(identity.Of)
                .ToArray()
        );

    private static IQueryable<T> FilteredByConditions(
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

    private static async Task<OneOf<Versioned<T>, NotFound>> EntityOrNotFound(IDocumentSession session, Guid id)
    {
        var mapping = await MappingWithTable(session);
        await using var rows = await session.ExecuteReaderAsync(
            CommandForTenant(
                session,
                $"select d.data, d.{mapping.Metadata.Version.Name}{ClassColumnOrEmpty(mapping)} "
                + $"from {mapping.TableName.QualifiedName} d where d.id = @id{TenantClauseOrEmpty(mapping)}{MartensFilterClauses(mapping)}",
                mapping,
                id
            )
        );
        return await rows.ReadAsync()
            ? OneOf<Versioned<T>, NotFound>.FromT0(
                new Versioned<T>(
#pragma warning disable SNIP1021_Cast
                    (T)session.DocumentStore.Options.Serializer()
                        .FromJson(
                            ClassOfRow(mapping, rows),
                            rows,
                            0
                        ),
#pragma warning restore SNIP1021_Cast
                    rows.GetGuid(1)
                )
            )
            : new NotFound(id);
    }

    private static string ClassColumnOrEmpty(IDocumentType mapping) =>
        mapping.IsHierarchy()
            ? $", d.{mapping.Metadata.DocumentType.Name}"
            : string.Empty;

    private static Type ClassOfRow(IDocumentType mapping, DbDataReader rows) =>
        mapping.IsHierarchy()
            ? mapping.TypeFor(
                rows.GetString(2)
            )
            : typeof(T);

    private static async Task<IReadOnlyDictionary<Guid, Guid>> VersionsOfTenant(
        IDocumentSession session, IDocumentType mapping, Guid[] ids, string settings
    )
    {
        var query = new NpgsqlCommand(
            $"{settings}select d.id, d.{mapping.Metadata.Version.Name} from {mapping.TableName.QualifiedName} d "
            + $"where d.id = any(@ids){TenantClauseOrEmpty(mapping)}{MartensFilterClauses(mapping)}"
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

    private static string TenantClauseOrEmpty(IDocumentType mapping) =>
        mapping.TenancyStyle == TenancyStyle.Conjoined
            ? $" and d.{mapping.Metadata.TenantId.Name} = @tenant"
            : string.Empty;

    private static string MartensFilterClauses(IDocumentType mapping) =>
        string.Concat(new MartenFilterClauses(mapping, typeof(T)));

    private static NpgsqlCommand CommandForTenant(IDocumentSession session, string statement, IDocumentType mapping, Guid id)
    {
        var query = new NpgsqlCommand(statement);
        query.Parameters.AddWithValue("id", id);
        if (mapping.TenancyStyle == TenancyStyle.Conjoined)
            query.Parameters.AddWithValue("tenant", session.TenantId);
        return query;
    }

    private static async Task<IDocumentType> MappingWithTable(IDocumentSession session)
    {
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        return session.DocumentStore.Options.FindOrResolveDocumentType(typeof(T));
    }
}
