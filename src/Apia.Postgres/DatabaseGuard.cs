using Apia.Memory.Store;
using Npgsql;

namespace Apia.Postgres;

/// <summary>A turn on a database, held by as many callers at once as it is wide, and given back when a holder's connection ends.</summary>
public sealed class DatabaseGuard(NpgsqlDataSource database, string name, int width, SemaphoreSlim gate)
    : GuardEnvelope(
        new LambdaGuard(async work =>
        {
            await gate.WaitAsync();
            try
            {
                await using var connection = await database.OpenConnectionAsync();
                await using var held = await Held(connection, name, width);
                await work();
            }
            finally
            {
                gate.Release();
            }
        })
    )
{
    private const int LONGEST_WAIT_SECONDS = 30;
    private const int MILLISECONDS_BETWEEN_TRIES = 5;

    /// <summary>A turn that admits as many callers of this process at once as it is wide.</summary>
    public DatabaseGuard(NpgsqlDataSource database, string name, int width)
        : this(
            database,
            name,
            width,
            new SemaphoreSlim(width, width)
        )
    {
    }

    /// <summary>The turn taken through the connection, waited for while as many holders as it is wide keep it.</summary>
    private static async Task<IAsyncDisposable> Held(NpgsqlConnection connection, string name, int width)
    {
        var waitedTime = TimeSpan.Zero;
        while (!await TurnTaken(connection, name, width))
        {
            if (waitedTime.TotalSeconds >= LONGEST_WAIT_SECONDS)
                throw new TimeoutException(
                    $"{width} holders of the turn {name} have kept it for longer than {LONGEST_WAIT_SECONDS} seconds. A "
                    + "commit is waiting on it."
                );
            await Task.Delay(MILLISECONDS_BETWEEN_TRIES);
            waitedTime += TimeSpan.FromMilliseconds(MILLISECONDS_BETWEEN_TRIES);
        }
        return new HeldTurn(connection);
    }

    /// <summary>Whether the connection took one of as many session locks of the named turn as it is wide.</summary>
    private static async Task<bool> TurnTaken(NpgsqlConnection connection, string name, int width)
    {
        await using var command = new NpgsqlCommand(
            "select exists (select from generate_series(0, $2 - 1) as slot "
            + "where pg_try_advisory_lock(hashtext($1), slot))",
            connection
        )
        {
            Parameters =
            {
                new NpgsqlParameter { Value = name },
                new NpgsqlParameter { Value = width }
            }
        };
        await using var rows = await command.ExecuteReaderAsync();
        return await rows.ReadAsync() && rows.GetBoolean(0);
    }

    /// <summary>A turn held through a connection, given back when it is disposed.</summary>
    private sealed class HeldTurn(NpgsqlConnection connection) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await using var command = new NpgsqlCommand("select pg_advisory_unlock_all()", connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
