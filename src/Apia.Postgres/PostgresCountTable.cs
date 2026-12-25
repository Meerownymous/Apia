using System.Runtime.CompilerServices;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>
/// The table <c>apia_commit_counts</c> in the schema of a Marten store, which spreads the count of each entity over rows
/// of its own.
/// </summary>
public sealed class PostgresCountTable : ICountTable
{
    private const string TABLE_NAME = "apia_commit_counts";

    /// <summary>The rows each entity's count is spread over, so two commits of one entity seldom raise the same row.</summary>
    private const int ROWS_PER_ENTITY = 64;

    private readonly IDocumentStore store;
    private readonly SemaphoreSlim creation;
    private readonly StrongBox<bool> standing;

    /// <summary>The table in the schema of the Marten store.</summary>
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
        // A table seen once stands for good, so the commits behind it pass without a turn.
        standing.Value
            ? Task.CompletedTask
            : TurnTakingCreation(store, creation, standing);

    public async Task<long> Count<T>(IDocumentSession session)
    {
        // A query of a missing table would end the transaction, so the table is looked up until it is seen once.
        if (!standing.Value)
            standing.Value = await TableStands(session, store);
        return standing.Value
            ? await StoredCount(session, store, typeof(T))
            : 0;
    }

    public void Raise<T>(IDocumentSession session)
    {
        // A raise of a missing table would end the transaction in its batch, and Marten would send the batch again.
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

    /// <summary>The creation of the table, once in turn, where nobody has seen it standing.</summary>
    private static async Task TurnTakingCreation(IDocumentStore store, SemaphoreSlim creation, StrongBox<bool> standing)
    {
        await creation.WaitAsync();
        try
        {
            // A creation that failed leaves the table missing, so the next one tries again.
            if (!standing.Value)
                await TableCreation(store);
            standing.Value = true;
        }
        finally
        {
            creation.Release();
        }
    }

    /// <summary>
    /// The creation of the schema and the table of commit counts, on a connection of its own, leaving standing ones as
    /// they are.
    /// </summary>
    private static async Task TableCreation(IDocumentStore store)
    {
        // A table created inside the transaction of a commit would clash with the one a commit beside it creates.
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

    /// <summary>Whether the table of commit counts stands in the schema, as the session sees it.</summary>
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

    /// <summary>The count of the entity summed over its rows, as the session reads it.</summary>
    private static async Task<long> StoredCount(IDocumentSession session, IDocumentStore store, Type entity)
    {
        var query = new NpgsqlCommand(
            $"select coalesce(sum(count), 0)::bigint from {QualifiedName(store)} where entity = @entity"
        );
        query.Parameters.AddWithValue(
            "entity",
            EntityName(entity)
        );
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() ? rows.GetInt64(0) : 0;
    }

    /// <summary>The name of the table, led by the schema of the store.</summary>
    private static string QualifiedName(IDocumentStore store) => $"{store.Options.DatabaseSchemaName}.{TABLE_NAME}";

    /// <summary>The name the table keeps the entity's count under.</summary>
    private static string EntityName(Type entity) => $"{entity}";
}
