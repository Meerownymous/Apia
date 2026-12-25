using System.Runtime.CompilerServices;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>The table <c>apia_commit_counts</c> in the schema of a Marten store.</summary>
// The count of one kind of entity is divided over many rows.
public sealed class PostgresCountTable : ICountTable
{
    private const string TABLE_NAME = "apia_commit_counts";

    /// <summary>How many rows the count of one kind of entity is divided over.</summary>
    // With many rows, two commits seldom change the same one.
    private const int ROWS_PER_ENTITY = 64;

    private readonly IDocumentStore store;
    private readonly SemaphoreSlim creation;
    private readonly StrongBox<bool> standing;

    /// <summary>The table in the schema of the given Marten store.</summary>
    public PostgresCountTable(IDocumentStore store)
        : this(
            store,
            new SemaphoreSlim(1, 1),
            new StrongBox<bool>(false)
        )
    {
    }

    private PostgresCountTable(IDocumentStore store, SemaphoreSlim creation, StrongBox<bool> standing)
    {
        this.store = store;
        this.creation = creation;
        this.standing = standing;
    }

    public Task Create() =>
        // A table that was seen once stays there, so later commits need not wait here.
        standing.Value
            ? Task.CompletedTask
            : TurnTakingCreation(store, creation, standing);

    public async Task<long> Count<T>(IDocumentSession session)
    {
        // A query on a missing table would abort the transaction. So the table is looked up first, until it is found
        // once.
        if (!standing.Value)
            standing.Value = await TableStands(session, store);
        return standing.Value
            ? await StoredCount(session, store, typeof(T))
            : 0;
    }

    public void Raise<T>(IDocumentSession session)
    {
        // If the table is missing, the write would abort the transaction, and Marten would send the batch again.
        if (!standing.Value)
            throw new PostgresException(
                $"The table {QualifiedName(store)} was not seen standing yet.",
                "ERROR",
                "ERROR",
                PostgresErrorCodes.UndefinedTable
            );
        session.QueueSqlCommand(
            $"insert into {QualifiedName(store)} as counted (entity, part, count) values (?, ?, 1) "
            + "on conflict (entity, part) do update set count = counted.count + 1",
            EntityName(typeof(T)),
            Random.Shared.Next(ROWS_PER_ENTITY)
        );
    }

    /// <summary>Creates the table if nobody has seen it yet, one caller at a time.</summary>
    private static async Task TurnTakingCreation(IDocumentStore store, SemaphoreSlim creation, StrongBox<bool> standing)
    {
        await creation.WaitAsync();
        try
        {
            // If creating the table failed, it is still missing, so the next caller tries again.
            if (!standing.Value)
                await TableCreation(store);
            standing.Value = true;
        }
        finally
        {
            creation.Release();
        }
    }

    /// <summary>Creates the schema and the table, if they do not exist yet.</summary>
    private static async Task TableCreation(IDocumentStore store)
    {
        // If the table were created inside the transaction of a commit, another commit could create it at the same time
        // and clash. So it is created on a connection of its own.
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        try
        {
            await new NpgsqlCommand(
                $"create schema if not exists {store.Options.DatabaseSchemaName}; "
                + $"create table if not exists {QualifiedName(store)} "
                + "(entity text not null, part integer not null, count bigint not null, primary key (entity, part))",
                connection
            ).ExecuteNonQueryAsync();
        }
        catch (PostgresException exception) when (
            exception.SqlState is PostgresErrorCodes.UniqueViolation
                or PostgresErrorCodes.DuplicateTable
                or PostgresErrorCodes.DuplicateSchema
        )
        {
        }
    }

    /// <summary>Whether the table exists, as the session sees it.</summary>
    private static async Task<bool> TableStands(IDocumentSession session, IDocumentStore store)
    {
        var query = new NpgsqlCommand("select to_regclass(@table) is not null");
        query.Parameters.AddWithValue(
            "table",
            QualifiedName(store)
        );
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() && rows.GetBoolean(0);
    }

    /// <summary>The commit count of the entity, added up over its rows.</summary>
    private static async Task<long> StoredCount(IDocumentSession session, IDocumentStore store, Type entity)
    {
        var query = new NpgsqlCommand($"select coalesce(sum(count), 0)::bigint from {QualifiedName(store)} where entity = @entity");
        query.Parameters.AddWithValue(
            "entity",
            EntityName(entity)
        );
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() ? rows.GetInt64(0) : 0;
    }

    /// <summary>The name of the table with its schema.</summary>
    private static string QualifiedName(IDocumentStore store) => $"{store.Options.DatabaseSchemaName}.{TABLE_NAME}";

    /// <summary>The name under which the table counts this kind of entity.</summary>
    private static string EntityName(Type entity) => $"{entity}";
}
