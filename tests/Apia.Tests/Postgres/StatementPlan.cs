using Apia.Test.Shared;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>Steps that Postgres would take to run a statement, one per line.</summary>
// Postgres avoids reading a whole table if there is any other way.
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
