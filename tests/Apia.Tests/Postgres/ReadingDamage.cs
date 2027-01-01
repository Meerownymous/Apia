using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>Damage to the readings of a schema until a moment, so that no such row can be read.</summary>
public sealed class ReadingDamage(string connection, string schema, DateTimeOffset until) : IDamage
{
    public async Task Happen()
    {
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        await using var tables = new NpgsqlCommand(
            "select table_name from information_schema.tables "
            + "where table_schema = @schema and table_name like 'mt_doc_reading%'",
            database
        );
        tables.Parameters.AddWithValue("schema", schema);
        await using var damage = new NpgsqlCommand(
            $"update {schema}.{await tables.ExecuteScalarAsync()} "
            + "set data = jsonb_set(data, '{ReadingId}', '\"none\"') "
            + "where (data ->> 'MeasuredAt')::timestamptz <= @until",
            database
        );
        damage.Parameters.AddWithValue("until", until);
        await damage.ExecuteNonQueryAsync();
    }
}
