using System.Data;
using Apia.Tests.Counting;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>The number of locks on a whole table that the work leaves in a schema.</summary>
// The tables are analysed first, so Postgres knows that they are small.
public sealed class WholeTableLockCount(string connection, string schema, Func<Task> work) : ICount
{
    public async Task<long> Number()
    {
        await using var database = NpgsqlDataSource.Create(connection);
        await using (var analysing = database.CreateCommand(
            $"analyze {schema}.mt_doc_post_ab04df70, {schema}.mt_doc_revisionpost_66a1f4ea"
        ))
            await analysing.ExecuteNonQueryAsync();
        // While an older serializable transaction still runs, Postgres keeps the predicate locks of the work after its
        // commit.
        await using var overlapping = await database.OpenConnectionAsync();
        await using var transaction = await overlapping.BeginTransactionAsync(IsolationLevel.Serializable);
        await using (var beginning = new NpgsqlCommand("select 1", overlapping))
            await beginning.ExecuteScalarAsync();
        await work();
        return await new StatementCount(
            database,
            "select count(*) from pg_locks l join pg_class c on c.oid = l.relation "
            + "join pg_namespace n on n.oid = c.relnamespace "
            + $"where l.mode = 'SIReadLock' and l.locktype = 'relation' and n.nspname = '{schema}'"
        ).Number();
    }
}
