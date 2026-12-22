using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>A trigger that makes each insert of a user into the schema take the given time.</summary>
public sealed class InsertDelayTrigger(NpgsqlDataSource database, string schema, int delayMs) : ITrigger
{
    public async Task Create()
    {
        await using var creation = database.CreateCommand(
            $"create function {schema}.slowed() returns trigger language plpgsql as "
            + $"$$ begin perform pg_sleep({delayMs} / 1000.0); return new; end $$; "
            + $"create trigger slowed before insert on {schema}.mt_doc_user "
            + $"for each row execute function {schema}.slowed()"
        );
        await creation.ExecuteNonQueryAsync();
    }
}
