using Apia.Test.Shared;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>The steps in which Postgres would run a statement, one line for each.</summary>
// Postgres is told to avoid reading a whole table if there is another way.
public sealed class StatementPlan(string connection, NpgsqlCommand statement)
    : EnumerableEnvelope<string>(
        Steps(connection, statement)
    )
{
    private static IEnumerable<string> Steps(string connection, NpgsqlCommand statement)
    {
        using var database = NpgsqlDataSource.Create(connection);
        using var opened = database.OpenConnection();
        using (var scanRuling = new NpgsqlCommand("set enable_seqscan = off; set enable_bitmapscan = off", opened))
            scanRuling.ExecuteNonQuery();
        using var explaining = new NpgsqlCommand($"explain {statement.CommandText}", opened);
        foreach (NpgsqlParameter parameter in statement.Parameters)
            explaining.Parameters.Add(parameter.Clone());
        using var reader = explaining.ExecuteReader();
        while (reader.Read())
            yield return reader.GetString(0);
    }
}
