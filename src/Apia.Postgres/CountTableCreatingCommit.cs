using System.Runtime.CompilerServices;
using Apia.Memory.Branch.Commit;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>A commit that creates the table of commit counts in the schema of a Marten store, where it is missing.</summary>
public sealed class CountTableCreatingCommit : CommitEnvelope
{
    private const string TABLE_NAME = "apia_commit_counts";

    /// <summary>The given commit, behind the creation of the table.</summary>
    public CountTableCreatingCommit(IDocumentStore store, ICommit inner)
        : this(
            store,
            inner,
            new SemaphoreSlim(1, 1),
            new StrongBox<bool>(false)
        )
    {
    }

    private CountTableCreatingCommit(IDocumentStore store, ICommit inner, SemaphoreSlim creation, StrongBox<bool> created)
        : base(async staged =>
        {
            await creation.WaitAsync();
            try
            {
                // A creation that failed leaves the table missing, so the next commit tries again.
                if (!created.Value)
                    await TableCreation(store);
                created.Value = true;
            }
            finally
            {
                creation.Release();
            }
            return await inner.Write(staged);
        })
    {
    }

    /// <summary>
    /// The creation of the schema and the table of commit counts, on a connection of its own, leaving standing ones as
    /// they are.
    /// </summary>
    private static async Task TableCreation(IDocumentStore store)
    {
        // A table created inside the commit's transaction would clash with the one a commit beside it creates.
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        try
        {
            await new NpgsqlCommand(
                $"create schema if not exists {store.Options.DatabaseSchemaName}; "
                + $"create table if not exists {store.Options.DatabaseSchemaName}.{TABLE_NAME} "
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
}
