using System.Collections.Concurrent;
using System.Diagnostics;
using Apia.Memory.Store;
using Npgsql;
using Lease = (int Slot, long Taken);

namespace Apia.Postgres;

/// <summary>A turn on a database, held by as many callers at once as it is wide, and given back when a holder's connection ends.</summary>
public sealed class DatabaseGuard : GuardEnvelope
{
    private const int LONGEST_WAIT_SECONDS = 30;
    private const int MILLISECONDS_BETWEEN_TRIES = 5;
    private const int MILLISECONDS_KEPT_IDLE = 5;
    private const int MILLISECONDS_LEASED = 1000;
    private const int MILLISECONDS_RESTING = 10;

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

    /// <summary>A turn whose callers of this process pass the gate first.</summary>
    public DatabaseGuard(NpgsqlDataSource database, string name, int width, SemaphoreSlim gate)
        : this(
            gate,
            new Session(
                database,
                name,
                width,
                new SemaphoreSlim(1, 1),
                new ConcurrentDictionary<string, Lazy<Task<NpgsqlConnection>>>(),
                new ConcurrentDictionary<int, long>(),
                new ConcurrentQueue<(Lease Lease, long IdleSince)>(),
                new SemaphoreSlim(0, int.MaxValue),
                new ConcurrentDictionary<int, long>(),
                new SemaphoreSlim(1, 1)
            )
        )
    {
    }

    /// <summary>A turn whose slots one session of the database holds for every caller of this process.</summary>
    private DatabaseGuard(SemaphoreSlim gate, Session session)
        : base(
            new LambdaGuard(async work =>
            {
                await gate.WaitAsync();
                try
                {
                    var lease = await Held(session);
                    try
                    {
                        await work();
                    }
                    finally
                    {
                        GiveBack(session, lease);
                    }
                }
                finally
                {
                    gate.Release();
                }
            })
        )
    {
    }

    /// <summary>A slot of the turn for one caller: one the session keeps idle, else one it locks, waited for while none is free.</summary>
    private static async Task<Lease> Held(Session session)
    {
        var waited = Stopwatch.StartNew();
        var held = (Found: false, Lease: (Slot: 0, Taken: 0L));
        while (!held.Found)
        {
            held = session.Available.Wait(0)
                ? Kept(session)
                : await Locked(session);
            if (held.Found)
                continue;
            if (waited.Elapsed.TotalSeconds >= LONGEST_WAIT_SECONDS)
                throw new TimeoutException(
                    $"{session.Width} holders of the turn {session.Name} have kept it for longer than "
                    + $"{LONGEST_WAIT_SECONDS} seconds. A commit is waiting on it."
                );
            // A slot that a caller of this process gives back meanwhile goes to this caller at once.
            if (await session.Available.WaitAsync(MILLISECONDS_BETWEEN_TRIES))
                held = Kept(session);
        }
        return held.Lease;
    }

    /// <summary>The slot that waited longest of those the session keeps idle, taken by a caller that holds its permit.</summary>
    private static (bool Found, Lease Lease) Kept(Session session) =>
        session.Idle.TryDequeue(out var kept)
            ? (Current(session, kept.Lease), kept.Lease)
            : (false, (0, 0L));

    /// <summary>A slot newly locked by the session, where one is free and no other caller of this process asks already.</summary>
    private static async Task<(bool Found, Lease Lease)> Locked(Session session) =>
        // One caller asks the database at a time, so giving a slot back never queues behind the waiting callers.
        session.Line.Wait(0)
            ? await Taken(session)
            : (false, (0, 0L));

    /// <summary>A slot that the session takes from the database while it holds the line, where one is free.</summary>
    private static async Task<(bool Found, Lease Lease)> Taken(Session session)
    {
        try
        {
            var now = Stopwatch.GetTimestamp();
            await using var command = new NpgsqlCommand(
                // A session takes a lock it holds once more, so a slot it holds is never tried.
                "select coalesce((select slot from generate_series(0, $2 - 1) as slot where case when slot = any($3) "
                + "then false else pg_try_advisory_lock(hashtext($1), slot) end limit 1), -1)",
                await Connection(session)
            )
            {
                Parameters =
                {
                    new NpgsqlParameter { Value = session.Name },
                    new NpgsqlParameter { Value = session.Width },
                    new NpgsqlParameter { Value = Excluded(session) }
                }
            };
            await using var rows = await command.ExecuteReaderAsync();
            var slot = await rows.ReadAsync() ? rows.GetInt32(0) : -1;
            if (slot >= 0)
                session.Leases[slot] = now;
            return (slot >= 0, (slot, now));
        }
        catch (Exception)
        {
            Forget(session);
            throw;
        }
        finally
        {
            session.Line.Release();
        }
    }

    /// <summary>The connection of the session, opened on first use.</summary>
    private static Task<NpgsqlConnection> Connection(Session session) =>
        session.Connections.GetOrAdd(
            session.Name,
            _ => new Lazy<Task<NpgsqlConnection>>(() =>
                session.Database.OpenConnectionAsync()
                    .AsTask()
            )
        ).Value;

    /// <summary>The slots the session holds, and those it gave back too recently to take again.</summary>
    private static int[] Excluded(Session session) =>
        session.Leases.Keys
            .Concat(
                session.Resting.Where(resting =>
                    Stopwatch.GetElapsedTime(resting.Value).TotalMilliseconds < MILLISECONDS_RESTING
                ).Select(resting => resting.Key)
            ).ToArray();

    /// <summary>Whether the session still holds the slot under the lease.</summary>
    private static bool Current(Session session, Lease lease) =>
        session.Leases.TryGetValue(lease.Slot, out var taken) && taken == lease.Taken;

    /// <summary>Keeps the slot for the next caller of this process, or gives it back to the database once its lease ran out.</summary>
    private static void GiveBack(Session session, Lease lease)
    {
        // A slot the session no longer holds went back to the database with the connection.
        if (Current(session, lease))
        {
            // A process that keeps its slots busy gives each back in turn, so the callers of another process get one.
            if (Stopwatch.GetElapsedTime(lease.Taken).TotalMilliseconds >= MILLISECONDS_LEASED)
                Rest(session, lease);
            else
                Keep(session, (lease, Stopwatch.GetTimestamp()));
        }
    }

    /// <summary>Gives the slot back to the database, and leaves it to the other processes for a while.</summary>
    private static void Rest(Session session, Lease lease)
    {
        session.Resting[lease.Slot] = Stopwatch.GetTimestamp();
        _ = Unlock(session, lease);
    }

    /// <summary>Keeps the slot idle for the next caller of this process, and gives it back where none takes it for a while.</summary>
    private static void Keep(Session session, (Lease Lease, long IdleSince) kept)
    {
        Lay(session, kept);
        // One sweep at a time gives back the slots kept idle too long, so a busy process starts no timer per turn.
        if (session.Sweeping.Wait(0))
            _ = Sweep(session);
    }

    /// <summary>Lays the slot among those the session keeps idle, for the caller that takes its permit.</summary>
    private static void Lay(Session session, (Lease Lease, long IdleSince) kept)
    {
        session.Idle.Enqueue(kept);
        session.Available.Release();
    }

    /// <summary>Gives back to the database each slot kept idle too long, until the session keeps none idle.</summary>
    private static async Task Sweep(Session session)
    {
        var sweeping = true;
        while (sweeping)
        {
            await Task.Delay(MILLISECONDS_KEPT_IDLE);
            await GiveBackUnused(session);
            session.Sweeping.Release();
            // A slot kept while this sweep ended asks for another one.
            sweeping = !session.Idle.IsEmpty && session.Sweeping.Wait(0);
        }
    }

    /// <summary>Gives back to the database the slots kept idle too long, the longest kept first.</summary>
    private static async Task GiveBackUnused(Session session)
    {
        var fresh = false;
        while (!fresh && session.Available.Wait(0) && session.Idle.TryDequeue(out var kept))
        {
            fresh = Stopwatch.GetElapsedTime(kept.IdleSince).TotalMilliseconds < MILLISECONDS_KEPT_IDLE;
            if (fresh)
                Lay(session, kept);
            else if (Current(session, kept.Lease))
                await Unlock(session, kept.Lease);
        }
    }

    /// <summary>Gives the slot back to the database, and closes the connection where the session holds no slot.</summary>
    private static async Task Unlock(Session session, Lease lease)
    {
        await session.Line.WaitAsync();
        try
        {
            if (Current(session, lease))
            {
                session.Leases.TryRemove(lease.Slot, out _);
                await using var command = new NpgsqlCommand(
                    "select pg_advisory_unlock(hashtext($1), $2)",
                    await Connection(session)
                )
                {
                    Parameters =
                    {
                        new NpgsqlParameter { Value = session.Name },
                        new NpgsqlParameter { Value = lease.Slot }
                    }
                };
                await command.ExecuteNonQueryAsync();
                // A process that holds no slot keeps no connection open for the turn.
                if (session.Leases.IsEmpty && session.Connections.TryRemove(session.Name, out var unused))
                    await (await unused.Value).DisposeAsync();
            }
        }
        catch (Exception)
        {
            // The slots of a session whose connection failed are given back by Postgres.
            Forget(session);
        }
        finally
        {
            session.Line.Release();
        }
    }

    /// <summary>Drops the connection of the session and every slot it held, and opens a new one on first use.</summary>
    private static void Forget(Session session)
    {
        session.Leases.Clear();
        while (session.Available.Wait(0))
            session.Idle.TryDequeue(out _);
        if (session.Connections.TryRemove(session.Name, out var lost))
            _ = End(session.Database, lost);
    }

    /// <summary>Ends the session of a connection that may still hold slots, so Postgres gives them back.</summary>
    private static async Task End(NpgsqlDataSource database, Lazy<Task<NpgsqlConnection>> connection)
    {
        try
        {
            // A connection that went back to the pool would keep its slots, so the pool closes it.
            database.Clear();
            await (await connection.Value).DisposeAsync();
        }
        catch (Exception)
        {
            // A connection that failed to open or broke has nothing left to end.
        }
    }

    /// <summary>One session of the database, holding the slots of a turn for the callers of this process.</summary>
    private sealed record Session(
        NpgsqlDataSource Database,
        string Name,
        int Width,
        SemaphoreSlim Line,
        ConcurrentDictionary<string, Lazy<Task<NpgsqlConnection>>> Connections,
        ConcurrentDictionary<int, long> Leases,
        ConcurrentQueue<(Lease Lease, long IdleSince)> Idle,
        SemaphoreSlim Available,
        ConcurrentDictionary<int, long> Resting,
        SemaphoreSlim Sweeping
    );
}
