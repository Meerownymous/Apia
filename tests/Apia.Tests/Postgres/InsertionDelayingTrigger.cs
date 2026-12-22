using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>A trigger that makes each insert into the table of the schema take the given time.</summary>
public sealed class InsertionDelayingTrigger(NpgsqlDataSource database, string schema, string table, int delayMs) : ITrigger
{
    public async Task Create()
    {
        await using var creation = database.CreateCommand(
            $"create function {schema}.slowed() returns trigger language plpgsql as "
            + $"$$ begin perform pg_sleep({delayMs} / 1000.0); return new; end $$; "
            + $"create trigger slowed before insert on {schema}.{table} "
            + $"for each row execute function {schema}.slowed()"
        );
        await creation.ExecuteNonQueryAsync();
    }
}
