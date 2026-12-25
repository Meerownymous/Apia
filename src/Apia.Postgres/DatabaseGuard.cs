using System.Collections.Concurrent;
using System.Diagnostics;
using Apia.Memory.Store;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>A turn on a database, shared by every guard of its name, and given back when a holder's connection ends.</summary>
public sealed class DatabaseGuard : GuardEnvelope
{
    private const int LONGEST_WAIT_SECONDS = 30;
    private const int PAUSE_BETWEEN_TRIES_MILLISECONDS = 5;
    private const int LONGEST_IDLE_MILLISECONDS = 5;
    private const int LONGEST_HOLD_MILLISECONDS = 1000;
    private const int YIELD_MILLISECONDS = 10;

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
            new ProcessGuard(gate),
            new DatabaseSlots(database, name, width),
            new HeldSlots(
                new SemaphoreSlim(1, 1),
                new ConcurrentDictionary<string, Lazy<Task<NpgsqlConnection>>>(),
                new ConcurrentDictionary<int, long>(),
                new ConcurrentDictionary<int, long>()
            ),
            new IdleSlots(
                new ConcurrentQueue<(Lease Lease, long IdleSince)>(),
                new SemaphoreSlim(0, int.MaxValue),
                new SemaphoreSlim(1, 1)
            )
        )
    {
    }

    /// <summary>A turn whose callers pass the gate, then hold a slot of the database while their work runs.</summary>
    private DatabaseGuard(IGuard gate, DatabaseSlots slots, HeldSlots held, IdleSlots idle)
        : base(
            new LambdaGuard(work =>
                gate.Run(async () =>
                    {
                        var lease = await Take(slots, held, idle);
                        try
                        {
                            await work();
                        }
                        finally
                        {
                            Release(slots, held, idle, lease);
                        }
                        return true;
                    }
                )
            )
        )
    {
    }

    /// <summary>Takes a slot for one caller, kept idle or newly locked, and waits while none is free.</summary>
    private static async Task<Lease> Take(DatabaseSlots slots, HeldSlots held, IdleSlots idle)
    {
        var waited = Stopwatch.StartNew();
        OneOf<Lease, None> taken = new None(typeof(Lease));
        while (!taken.Match(lease => true, _ => false) && waited.Elapsed.TotalSeconds < LONGEST_WAIT_SECONDS)
        {
            taken = idle.Permits.Wait(0)
                ? TakeIdle(held, idle)
                : await Lock(slots, held);
            // A slot that a caller of this process gives back meanwhile goes to this caller at once.
            if (!taken.Match(lease => true, _ => false) && await idle.Permits.WaitAsync(PAUSE_BETWEEN_TRIES_MILLISECONDS))
                taken = TakeIdle(held, idle);
        }
        return taken.Match(
            lease => lease,
            _ => throw new TimeoutException(
                $"{slots.Width} holders of the turn {slots.Name} have kept it for longer than "
                + $"{LONGEST_WAIT_SECONDS} seconds. A commit is waiting on it."
            )
        );
    }

    /// <summary>Takes the slot kept idle longest, with the permit the caller holds, where this process still holds it.</summary>
    private static OneOf<Lease, None> TakeIdle(HeldSlots held, IdleSlots idle) =>
        idle.Queue.TryDequeue(out var kept) && Holds(held, kept.Lease)
            ? kept.Lease
            : new None(typeof(Lease));

    /// <summary>Locks a free slot, where no other caller of this process uses the connection.</summary>
    private static async Task<OneOf<Lease, None>> Lock(DatabaseSlots slots, HeldSlots held) =>
        // One caller asks the database at a time, so giving a slot back never queues behind the waiting callers.
        held.ConnectionTurn.Wait(0)
            ? await LockFirstFree(slots, held)
            : new None(typeof(Lease));

    /// <summary>Locks the first slot that no session holds, and gives back the turn on the connection.</summary>
    private static async Task<OneOf<Lease, None>> LockFirstFree(DatabaseSlots slots, HeldSlots held)
    {
        try
        {
            var now = Stopwatch.GetTimestamp();
            await using var command = new NpgsqlCommand(
                // A session takes a lock it holds once more, so a slot it holds is never tried.
                // The filter runs row by row under the limit; a lock that Postgres takes past it goes with the last slot.
                "select slot from generate_series(0, $2 - 1) as slot where case when slot = any($3) "
                + "then false else pg_try_advisory_lock(hashtext($1), slot) end limit 1",
                await Connection(slots, held)
            )
            {
                Parameters =
                {
                    new NpgsqlParameter { Value = slots.Name },
                    new NpgsqlParameter { Value = slots.Width },
                    new NpgsqlParameter { Value = ExcludedSlots(held) }
                }
            };
            await using var rows = await command.ExecuteReaderAsync();
            OneOf<Lease, None> locked = new None(typeof(Lease));
            if (await rows.ReadAsync())
            {
                var lease = new Lease(
                    rows.GetInt32(0),
                    now
                );
                held.Leases[lease.Slot] = lease.Taken;
                locked = lease;
            }
            return locked;
        }
        catch (Exception)
        {
            Forget(slots, held);
            throw;
        }
        finally
        {
            held.ConnectionTurn.Release();
        }
    }

    /// <summary>The connection of this process for the turn, opened on first use.</summary>
    private static Task<NpgsqlConnection> Connection(DatabaseSlots slots, HeldSlots held) =>
        held.Connection.GetOrAdd(
            slots.Name,
            _ => new Lazy<Task<NpgsqlConnection>>(() =>
                slots.Database.OpenConnectionAsync()
                    .AsTask()
            )
        ).Value;

    /// <summary>The slots this process holds, and those it yielded too recently to take again.</summary>
    private static int[] ExcludedSlots(HeldSlots held) =>
        held.Leases.Keys
            .Concat(
                held.Yielded.Where(yielded =>
                    Stopwatch.GetElapsedTime(yielded.Value).TotalMilliseconds < YIELD_MILLISECONDS
                ).Select(yielded => yielded.Key)
            ).ToArray();

    /// <summary>Whether this process still holds the slot under the lease.</summary>
    private static bool Holds(HeldSlots held, Lease lease) =>
        held.Leases.TryGetValue(lease.Slot, out var taken) && taken == lease.Taken;

    /// <summary>Keeps the slot idle in this process, or yields it to the database once it was held long.</summary>
    private static void Release(DatabaseSlots slots, HeldSlots held, IdleSlots idle, Lease lease)
    {
        // A slot this process no longer holds went back to the database with the connection.
        if (Holds(held, lease))
        {
            // A process that keeps its slots busy yields each in turn, so the callers of another process get one.
            if (Stopwatch.GetElapsedTime(lease.Taken).TotalMilliseconds >= LONGEST_HOLD_MILLISECONDS)
                Yield(slots, held, lease);
            else
                Keep(slots, held, idle, (lease, Stopwatch.GetTimestamp()));
        }
    }

    /// <summary>Unlocks the slot, and leaves it untried by this process for a while.</summary>
    private static void Yield(DatabaseSlots slots, HeldSlots held, Lease lease)
    {
        held.Yielded[lease.Slot] = Stopwatch.GetTimestamp();
        _ = Unlock(slots, held, lease);
    }

    /// <summary>Keeps the slot idle, and unlocks it where it stays idle too long.</summary>
    private static void Keep(DatabaseSlots slots, HeldSlots held, IdleSlots idle, (Lease Lease, long IdleSince) kept)
    {
        Offer(idle, kept);
        // One sweep at a time unlocks the slots kept idle too long, so a busy process starts no timer per turn.
        if (idle.SweepTurn.Wait(0))
            _ = Sweep(slots, held, idle);
    }

    /// <summary>Lays the slot among the idle ones, with a permit to take it.</summary>
    private static void Offer(IdleSlots idle, (Lease Lease, long IdleSince) kept)
    {
        idle.Queue.Enqueue(kept);
        idle.Permits.Release();
    }

    /// <summary>Unlocks each slot kept idle too long, until none is kept idle.</summary>
    private static async Task Sweep(DatabaseSlots slots, HeldSlots held, IdleSlots idle)
    {
        var sweeping = true;
        while (sweeping)
        {
            await Task.Delay(LONGEST_IDLE_MILLISECONDS);
            foreach (var lease in TakeOverdue(idle))
                await Unlock(slots, held, lease);
            idle.SweepTurn.Release();
            // A slot kept while this sweep ended asks for another one.
            sweeping = !idle.Queue.IsEmpty && idle.SweepTurn.Wait(0);
        }
    }

    /// <summary>Takes the idle slots kept too long, the longest kept first.</summary>
    private static List<Lease> TakeOverdue(IdleSlots idle)
    {
        var overdue = new List<Lease>();
        var fresh = false;
        while (!fresh && idle.Permits.Wait(0) && idle.Queue.TryDequeue(out var kept))
        {
            fresh = Stopwatch.GetElapsedTime(kept.IdleSince).TotalMilliseconds < LONGEST_IDLE_MILLISECONDS;
            if (fresh)
                Offer(idle, kept);
            else
                overdue.Add(kept.Lease);
        }
        return overdue;
    }

    /// <summary>Unlocks the slot, and closes the connection where this process holds no slot.</summary>
    private static async Task Unlock(DatabaseSlots slots, HeldSlots held, Lease lease)
    {
        await held.ConnectionTurn.WaitAsync();
        try
        {
            if (Holds(held, lease))
            {
                held.Leases.TryRemove(lease.Slot, out _);
                var connection = await Connection(slots, held);
                await using var command = held.Leases.IsEmpty
                    // The last slot unlocks every lock of the connection, so a lock that slipped past the limit goes too.
                    ? new NpgsqlCommand("select pg_advisory_unlock_all()", connection)
                    : UnlockCommand(slots, lease, connection);
                await command.ExecuteNonQueryAsync();
                // A process that holds no slot keeps no connection open for the turn.
                if (held.Leases.IsEmpty && held.Connection.TryRemove(slots.Name, out _))
                    await connection.DisposeAsync();
            }
        }
        catch (Exception)
        {
            Forget(slots, held);
        }
        finally
        {
            held.ConnectionTurn.Release();
        }
    }

    /// <summary>The command that unlocks the slot of the lease on the connection.</summary>
    private static NpgsqlCommand UnlockCommand(DatabaseSlots slots, Lease lease, NpgsqlConnection connection) =>
        new(
            "select pg_advisory_unlock(hashtext($1), $2)",
            connection
        )
        {
            Parameters =
            {
                new NpgsqlParameter { Value = slots.Name },
                new NpgsqlParameter { Value = lease.Slot }
            }
        };

    /// <summary>Drops the connection of this process and every slot it held, and opens a new one on first use.</summary>
    private static void Forget(DatabaseSlots slots, HeldSlots held)
    {
        // A slot still kept idle is no longer held, so the next caller that takes it passes it by.
        held.Leases.Clear();
        if (held.Connection.TryRemove(slots.Name, out var lost))
            _ = Discard(lost);
    }

    /// <summary>Unlocks every slot of a connection that may have failed, and closes it.</summary>
    private static async Task Discard(Lazy<Task<NpgsqlConnection>> lost)
    {
        try
        {
            var connection = await lost.Value;
            await using (connection)
            {
                // A connection that goes back to the pool would keep its slots; one that broke leaves the pool.
                await using var command = new NpgsqlCommand("select pg_advisory_unlock_all()", connection);
                await command.ExecuteNonQueryAsync();
            }
        }
        catch (Exception)
        {
            // A connection that failed to open or broke holds no slot any more.
        }
    }

    /// <summary>A slot of the turn, held since the given timestamp.</summary>
    private sealed record Lease(int Slot, long Taken);

    /// <summary>The slots of a turn on a database, locked under its name, as many as it is wide.</summary>
    private sealed record DatabaseSlots(NpgsqlDataSource Database, string Name, int Width);

    /// <summary>The slots this process holds through its one connection, the turn on that connection, and the slots it yielded lately.</summary>
    private sealed record HeldSlots(
        SemaphoreSlim ConnectionTurn,
        ConcurrentDictionary<string, Lazy<Task<NpgsqlConnection>>> Connection,
        ConcurrentDictionary<int, long> Leases,
        ConcurrentDictionary<int, long> Yielded
    );

    /// <summary>The slots this process keeps idle, a permit for each, and the turn to sweep them.</summary>
    private sealed record IdleSlots(
        ConcurrentQueue<(Lease Lease, long IdleSince)> Queue,
        SemaphoreSlim Permits,
        SemaphoreSlim SweepTurn
    );
}
