using System.Collections.Concurrent;
using System.Diagnostics;
using Apia.Memory.Store;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>A turn on a database for a limited number of callers, across all processes.</summary>
// Guards with the same name share it. If the connection of a process ends, its turns are free again.
// Each turn is a slot, which an advisory lock of Postgres protects. A process keeps a free slot for a short time, for
// its next caller.
public sealed class DatabaseGuard : GuardEnvelope
{
    private const int LONGEST_WAIT_SECONDS = 30;
    private const int PAUSE_BETWEEN_TRIES_MILLISECONDS = 5;
    private const int LONGEST_IDLE_MILLISECONDS = 5;
    private const int LONGEST_HOLD_MILLISECONDS = 1000;
    private const int YIELD_MILLISECONDS = 10;

    /// <summary>A turn that this many callers have at the same time.</summary>
    public DatabaseGuard(NpgsqlDataSource database, string name, int width)
        : this(
            database,
            name,
            width,
            new SemaphoreSlim(width, width)
        )
    {
    }

    /// <summary>A turn whose callers in this process first pass the given semaphore.</summary>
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

    /// <summary>
    /// A turn whose callers pass the gate and then have a slot of the database while their work runs.
    /// </summary>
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

    /// <summary>Takes a slot for one caller, idle or newly locked, and waits while none is free.</summary>
    private static async Task<Lease> Take(DatabaseSlots slots, HeldSlots held, IdleSlots idle)
    {
        var waited = Stopwatch.StartNew();
        OneOf<Lease, None> taken = new None(typeof(Lease));
        while (!taken.Match(lease => true, _ => false) && waited.Elapsed.TotalSeconds < LONGEST_WAIT_SECONDS)
        {
            taken = idle.Permits.Wait(0)
                ? TakeIdle(held, idle)
                : await Lock(slots, held);
            // If a caller of this process gives a slot back meanwhile, this caller gets it at once.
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

    /// <summary>Takes the slot that has been idle longest, if this process still has it.</summary>
    private static OneOf<Lease, None> TakeIdle(HeldSlots held, IdleSlots idle) =>
        // The caller already has the permit for this slot.
        idle.Queue.TryDequeue(out var kept) && Holds(held, kept.Lease)
            ? kept.Lease
            : new None(typeof(Lease));

    /// <summary>Locks a free slot, unless another caller of this process is using the connection.</summary>
    private static async Task<OneOf<Lease, None>> Lock(DatabaseSlots slots, HeldSlots held) =>
        // Only one caller asks the database at a time, so giving a slot back never waits behind many callers.
        held.ConnectionTurn.Wait(0)
            ? await LockFirstFree(slots, held)
            : new None(typeof(Lease));

    /// <summary>Locks the first slot that no session has, and then lets others use the connection.</summary>
    private static async Task<OneOf<Lease, None>> LockFirstFree(DatabaseSlots slots, HeldSlots held)
    {
        try
        {
            var now = Stopwatch.GetTimestamp();
            await using var command = new NpgsqlCommand(
                // Postgres lets a session lock again what it has locked already, so its own slots are left out.
                // Postgres checks row by row until the limit is reached. If it locks one slot too many, that lock ends
                // together with the last slot.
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

    /// <summary>The connection that this process uses for its slots, opened on first use.</summary>
    private static Task<NpgsqlConnection> Connection(DatabaseSlots slots, HeldSlots held) =>
        held.Connection.GetOrAdd(
            slots.Name,
            _ => new Lazy<Task<NpgsqlConnection>>(() =>
                slots.Database.OpenConnectionAsync()
                    .AsTask()
            )
        ).Value;

    /// <summary>The slots that this process has, and those that it gave to others a short time ago.</summary>
    private static int[] ExcludedSlots(HeldSlots held) =>
        held.Leases.Keys
            .Concat(
                held.Yielded.Where(yielded =>
                    Stopwatch.GetElapsedTime(yielded.Value).TotalMilliseconds < YIELD_MILLISECONDS
                ).Select(yielded => yielded.Key)
            ).ToArray();

    /// <summary>Whether this process still has the slot of this lease.</summary>
    private static bool Holds(HeldSlots held, Lease lease) =>
        held.Leases.TryGetValue(lease.Slot, out var taken) && taken == lease.Taken;

    /// <summary>Keeps the slot idle in this process, or gives it back to the database if it was kept long.</summary>
    private static void Release(DatabaseSlots slots, HeldSlots held, IdleSlots idle, Lease lease)
    {
        // If this process no longer has the slot, it went back to the database when the connection closed.
        if (Holds(held, lease))
        {
            // A busy process gives back each slot after some time, so the callers of other processes get one too.
            if (Stopwatch.GetElapsedTime(lease.Taken).TotalMilliseconds >= LONGEST_HOLD_MILLISECONDS)
                Yield(slots, held, lease);
            else
                Keep(slots, held, idle, (lease, Stopwatch.GetTimestamp()));
        }
    }

    /// <summary>Unlocks the slot, which this process then does not lock again for a short time.</summary>
    private static void Yield(DatabaseSlots slots, HeldSlots held, Lease lease)
    {
        held.Yielded[lease.Slot] = Stopwatch.GetTimestamp();
        _ = Unlock(slots, held, lease);
    }

    /// <summary>Keeps the slot idle, and unlocks it if it stays idle too long.</summary>
    private static void Keep(DatabaseSlots slots, HeldSlots held, IdleSlots idle, (Lease Lease, long IdleSince) kept)
    {
        Offer(idle, kept);
        // Only one sweep at a time unlocks the slots that stayed idle too long, so a busy process needs no timer for
        // each turn.
        if (idle.SweepTurn.Wait(0))
            _ = Sweep(slots, held, idle);
    }

    /// <summary>Adds the slot to the idle ones, with a permit to take it.</summary>
    private static void Offer(IdleSlots idle, (Lease Lease, long IdleSince) kept)
    {
        idle.Queue.Enqueue(kept);
        idle.Permits.Release();
    }

    /// <summary>Unlocks the slots that stay idle too long, until no slot is idle.</summary>
    private static async Task Sweep(DatabaseSlots slots, HeldSlots held, IdleSlots idle)
    {
        var sweeping = true;
        while (sweeping)
        {
            await Task.Delay(LONGEST_IDLE_MILLISECONDS);
            foreach (var lease in TakeOverdue(idle))
                await Unlock(slots, held, lease);
            idle.SweepTurn.Release();
            // If a slot became idle while this sweep ended, another sweep is needed.
            sweeping = !idle.Queue.IsEmpty && idle.SweepTurn.Wait(0);
        }
    }

    /// <summary>Takes the slots that were idle too long, the oldest first.</summary>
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

    /// <summary>Unlocks the slot, and closes the connection if this process has no slot left.</summary>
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
                    // With the last slot, every lock of the connection is released, also one that was locked by
                    // accident.
                    ? new NpgsqlCommand("select pg_advisory_unlock_all()", connection)
                    : UnlockCommand(slots, lease, connection);
                await command.ExecuteNonQueryAsync();
                // A process without slots needs no open connection.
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

    /// <summary>Gives up the connection of this process and all its slots.</summary>
    // The next use opens a new connection.
    private static void Forget(DatabaseSlots slots, HeldSlots held)
    {
        // A slot in the idle queue no longer counts then, so the next caller that finds it leaves it out.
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
                // A connection that goes back to the pool would keep its locks. A broken one leaves the pool.
                await using var command = new NpgsqlCommand("select pg_advisory_unlock_all()", connection);
                await command.ExecuteNonQueryAsync();
            }
        }
        catch (Exception)
        {
            // A connection that did not open, or that broke, has no slot any more.
        }
    }

    /// <summary>A slot that this process has, and the time when it took it.</summary>
    private sealed record Lease(int Slot, long Taken);

    /// <summary>The slots of a turn: the database, the name of the turn, and how many slots there are.</summary>
    private sealed record DatabaseSlots(NpgsqlDataSource Database, string Name, int Width);

    /// <summary>
    /// What this process has: its one connection, the turn to use it, its slots, and those it gave back lately.
    /// </summary>
    private sealed record HeldSlots(
        SemaphoreSlim ConnectionTurn,
        ConcurrentDictionary<string, Lazy<Task<NpgsqlConnection>>> Connection,
        ConcurrentDictionary<int, long> Leases,
        ConcurrentDictionary<int, long> Yielded
    );

    /// <summary>The idle slots of this process, a permit for each, and the turn to sweep them.</summary>
    private sealed record IdleSlots(
        ConcurrentQueue<(Lease Lease, long IdleSince)> Queue,
        SemaphoreSlim Permits,
        SemaphoreSlim SweepTurn
    );
}
