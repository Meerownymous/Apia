using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>The plan of Postgres for the statement, without a scan of the whole table where another way is open.</summary>
public sealed class StatementPlan(string connection, NpgsqlCommand statement) : IPlan
{
    public async Task<string> Text()
    {
        await using var database = NpgsqlDataSource.Create(connection);
        await using var opened = await database.OpenConnectionAsync();
        await using (var scanRuling = new NpgsqlCommand("set enable_seqscan = off; set enable_bitmapscan = off", opened))
            await scanRuling.ExecuteNonQueryAsync();
        await using var explaining = new NpgsqlCommand($"explain {statement.CommandText}", opened);
        foreach (NpgsqlParameter parameter in statement.Parameters)
            explaining.Parameters.Add(parameter.Clone());
        var lines = new List<string>();
        await using (var reader = await explaining.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                lines.Add(
                    reader.GetString(0)
                );
        return string.Join("\n", lines);
    }
}
