using Apia.Test.Shared;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>
/// The steps of the Postgres plan for the statement, one line each, without a scan of the whole table where another way
/// is open.
/// </summary>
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
