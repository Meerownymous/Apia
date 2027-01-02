using System.Runtime.CompilerServices;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>Commit counts in the table <c>apia_commit_counts</c> in the schema of a Marten store.</summary>
// It creates the table on a connection of its own. Without the table, a count is zero, and raising it throws
// PostgresException with state UndefinedTable.
public sealed class PostgresSessionCounts : ISessionCounts
{
    private const string TABLE_NAME = "apia_commit_counts";

    private const int ROWS_PER_ENTITY = 64;

    private readonly IDocumentStore store;
    private readonly SemaphoreSlim creation;
    private readonly StrongBox<bool> standing;

    public PostgresSessionCounts(IDocumentStore store)
        : this(
            store,
            new SemaphoreSlim(1, 1),
            new StrongBox<bool>(false)
        )
    {
    }

    private PostgresSessionCounts(IDocumentStore store, SemaphoreSlim creation, StrongBox<bool> standing)
    {
        this.store = store;
        this.creation = creation;
        this.standing = standing;
    }

    public Task Create() =>
        standing.Value
            ? Task.CompletedTask
            : CreateTableOnce(store, creation, standing);

    public async Task<long> Count<T>(IDocumentSession session)
    {
        if (!standing.Value)
            standing.Value = await SeesTable(session, store);
        return standing.Value
            ? await SummedCommitCount(session, store, typeof(T))
            : 0;
    }

    public void Raise<T>(IDocumentSession session)
    {
        if (!standing.Value)
            throw new PostgresException(
                $"The table {QualifiedTableName(store)} was not seen standing yet.",
                "ERROR",
                "ERROR",
                PostgresErrorCodes.UndefinedTable
            );
        session.QueueSqlCommand(
            $"insert into {QualifiedTableName(store)} as counted (entity, part, count) values (?, ?, 1) "
            + "on conflict (entity, part) do update set count = counted.count + 1",
            EntityName(typeof(T)),
            Random.Shared.Next(ROWS_PER_ENTITY)
        );
    }

    private static async Task CreateTableOnce(IDocumentStore store, SemaphoreSlim creation, StrongBox<bool> standing)
    {
        await creation.WaitAsync();
        try
        {
            if (!standing.Value)
                await CreateTableOutsideTransaction(store);
            standing.Value = true;
        }
        finally
        {
            creation.Release();
        }
    }

    private static async Task CreateTableOutsideTransaction(IDocumentStore store)
    {
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        try
        {
            await new NpgsqlCommand(
                $"create schema if not exists {store.Options.DatabaseSchemaName}; "
                + $"create table if not exists {QualifiedTableName(store)} "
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

    private static async Task<bool> SeesTable(IDocumentSession session, IDocumentStore store)
    {
        var query = new NpgsqlCommand("select to_regclass(@table) is not null");
        query.Parameters.AddWithValue(
            "table",
            QualifiedTableName(store)
        );
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() && rows.GetBoolean(0);
    }

    private static async Task<long> SummedCommitCount(IDocumentSession session, IDocumentStore store, Type entity)
    {
        var query = new NpgsqlCommand(
            $"select coalesce(sum(count), 0)::bigint from {QualifiedTableName(store)} where entity = @entity"
        );
        query.Parameters.AddWithValue(
            "entity",
            EntityName(entity)
        );
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() ? rows.GetInt64(0) : 0;
    }

    private static string QualifiedTableName(IDocumentStore store) => $"{store.Options.DatabaseSchemaName}.{TABLE_NAME}";

    private static string EntityName(Type entity) => $"{entity}";
}
