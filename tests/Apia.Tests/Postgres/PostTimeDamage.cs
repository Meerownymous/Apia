using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>Damage to the time of each post in the schema, so no row reads as a post any longer.</summary>
public sealed class PostTimeDamage(string connection, string schema) : IDamage
{
    public async Task Happen()
    {
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync();
        await using var tables = new NpgsqlCommand(
            "select table_name from information_schema.tables "
            + "where table_schema = @schema and table_name like 'mt_doc_post%'",
            database
        );
        tables.Parameters.AddWithValue("schema", schema);
        await using var damage = new NpgsqlCommand(
            $"update {schema}.{await tables.ExecuteScalarAsync()} "
            + "set data = jsonb_set(data, '{CreatedAt}', '\"never\"')",
            database
        );
        await damage.ExecuteNonQueryAsync();
    }
}
