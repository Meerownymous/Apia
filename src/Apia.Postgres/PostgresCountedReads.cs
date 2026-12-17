using System.Data;
using System.Runtime.CompilerServices;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;
using Marten;
using Marten.Services;
using Npgsql;

namespace Apia.Postgres;

/// <summary>
/// Reads of the entities of a Marten store, each in a transaction of its own that reads them and their commit count at
/// one state.
/// </summary>
public sealed class PostgresCountedReads : ICountedReads
{
    private const string TABLE_NAME = "apia_commit_counts";

    private readonly IDocumentStore documents;
    private readonly Func<IDocumentSession, IStores> sessionAsStores;
    private readonly StrongBox<bool> tableSeen;

    /// <summary>Reads of the Marten store through the stores the function makes of a session.</summary>
    public PostgresCountedReads(IDocumentStore documents, Func<IDocumentSession, IStores> sessionAsStores)
        : this(
            documents,
            sessionAsStores,
            new StrongBox<bool>(false)
        )
    {
    }

    private PostgresCountedReads(
        IDocumentStore documents, Func<IDocumentSession, IStores> sessionAsStores, StrongBox<bool> tableSeen
    )
    {
        this.documents = documents;
        this.sessionAsStores = sessionAsStores;
        this.tableSeen = tableSeen;
    }

    public IAsyncEnumerable<T> Entities<T>(Func<long, IStores, IAsyncEnumerable<T>> entities) =>
        EntitiesInTransaction(documents, sessionAsStores, tableSeen, entities);

    /// <summary>The entities the stores read beside their commit count, in one transaction that closes behind them.</summary>
    private static async IAsyncEnumerable<T> EntitiesInTransaction<T>(
        IDocumentStore documents,
        Func<IDocumentSession, IStores> sessionAsStores,
        StrongBox<bool> tableSeen,
        Func<long, IStores, IAsyncEnumerable<T>> entities
    )
    {
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // Two connections of a pool of replicas may see two states, so the count and the reads share one transaction.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        await using var session = documents.LightweightSession(
            SessionOptions.ForTransaction(transaction)
        );
        await foreach (var entity in
            entities(
                await Count<T>(session, tableSeen),
                sessionAsStores(session)
            )
        )
            yield return entity;
    }

    /// <summary>The commit count of the entity in the session, zero where the table of commit counts is missing.</summary>
    private static async Task<long> Count<T>(IDocumentSession session, StrongBox<bool> tableSeen)
    {
        // A query of a missing table would end the transaction, so the table is looked up until it is seen once.
        if (!tableSeen.Value)
            tableSeen.Value = await IsTable(session);
        return tableSeen.Value
            ? await new PostgresCommitCounts(session)
                .Count<T>()
            : 0;
    }

    /// <summary>Whether the table of commit counts stands in the schema of the session.</summary>
    private static async Task<bool> IsTable(IDocumentSession session)
    {
        var query = new NpgsqlCommand("select to_regclass(@table) is not null");
        query.Parameters.AddWithValue(
            "table",
            $"{session.DocumentStore.Options.DatabaseSchemaName}.{TABLE_NAME}"
        );
        await using var rows = await session.ExecuteReaderAsync(query);
        return await rows.ReadAsync() && rows.GetBoolean(0);
    }
}
