using System.Collections.Concurrent;
using System.Diagnostics;
using Apia.Memory.Store;
using Npgsql;
using OneOf;

namespace Apia.Postgres;

/// <summary>Turn on a database for a limited number of callers, across all processes.</summary>
// Guards with the same name share it. If a process loses its connection, its turns are free again.
public sealed class DatabaseGuard : GuardEnvelope
{
    private const int LONGEST_WAIT_SECONDS = 30;
    private const int PAUSE_BETWEEN_TRIES_MILLISECONDS = 5;
    private const int LONGEST_IDLE_MILLISECONDS = 5;
    private const int LONGEST_HOLD_MILLISECONDS = 1000;
    private const int YIELD_MILLISECONDS = 10;

    /// <summary>Turn that this many callers have at the same time.</summary>
    public DatabaseGuard(NpgsqlDataSource database, string name, int width)
        : this(
            database,
            name,
            width,
            new SemaphoreSlim(width, width)
        )
    {
    }

    /// <summary>Turn whose callers in this process first pass the semaphore.</summary>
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

    private DatabaseGuard(IGuard gate, DatabaseSlots slots, HeldSlots held, IdleSlots idle)
        : base(
            new LambdaGuard(work =>
                gate.Run(async () =>
                    {
                        var lease = await TakeSlotOrThrow(slots, held, idle);
                        try
                        {
                            await work();
                        }
                        finally
                        {
                            KeepOrYieldSlot(slots, held, idle, lease);
                        }
                        return true;
                    }
                )
            )
        )
    {
    }

    private static async Task<Lease> TakeSlotOrThrow(DatabaseSlots slots, HeldSlots held, IdleSlots idle)
    {
        var waited = Stopwatch.StartNew();
        OneOf<Lease, None> taken = new None(typeof(Lease));
        while (!taken.Match(lease => true, _ => false) && waited.Elapsed.TotalSeconds < LONGEST_WAIT_SECONDS)
        {
            taken = idle.Permits.Wait(0)
                ? TakeLongestIdleSlot(held, idle)
                : await LockUnlessConnectionBusy(slots, held);
            if (!taken.Match(lease => true, _ => false) && await idle.Permits.WaitAsync(PAUSE_BETWEEN_TRIES_MILLISECONDS))
                taken = TakeLongestIdleSlot(held, idle);
        }
        return taken.Match(
            lease => lease,
            _ => throw new TimeoutException(
                $"{slots.Width} holders of the turn {slots.Name} have kept it for longer than "
                + $"{LONGEST_WAIT_SECONDS} seconds. A commit is waiting on it."
            )
        );
    }

    private static OneOf<Lease, None> TakeLongestIdleSlot(HeldSlots held, IdleSlots idle) =>
        idle.Queue.TryDequeue(out var kept) && StillHolds(held, kept.Lease)
            ? kept.Lease
            : new None(typeof(Lease));

    private static async Task<OneOf<Lease, None>> LockUnlessConnectionBusy(DatabaseSlots slots, HeldSlots held) =>
        held.ConnectionTurn.Wait(0)
            ? await LockFirstFreeSlot(slots, held)
            : new None(typeof(Lease));

    private static async Task<OneOf<Lease, None>> LockFirstFreeSlot(DatabaseSlots slots, HeldSlots held)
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
                await GetOrOpenConnection(slots, held)
            )
            {
                Parameters =
                {
                    new NpgsqlParameter { Value = slots.Name },
                    new NpgsqlParameter { Value = slots.Width },
                    new NpgsqlParameter { Value = HeldOrYieldedSlots(held) }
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
            ForgetConnection(slots, held);
            throw;
        }
        finally
        {
            held.ConnectionTurn.Release();
        }
    }

    private static Task<NpgsqlConnection> GetOrOpenConnection(DatabaseSlots slots, HeldSlots held) =>
        held.Connection.GetOrAdd(
            slots.Name,
            _ => new Lazy<Task<NpgsqlConnection>>(() =>
                slots.Database.OpenConnectionAsync()
                    .AsTask()
            )
        ).Value;

    private static int[] HeldOrYieldedSlots(HeldSlots held) =>
        held.Leases.Keys
            .Concat(
                held.Yielded.Where(yielded =>
                    Stopwatch.GetElapsedTime(yielded.Value).TotalMilliseconds < YIELD_MILLISECONDS
                ).Select(yielded => yielded.Key)
            ).ToArray();

    private static bool StillHolds(HeldSlots held, Lease lease) =>
        held.Leases.TryGetValue(lease.Slot, out var taken) && taken == lease.Taken;

    private static void KeepOrYieldSlot(DatabaseSlots slots, HeldSlots held, IdleSlots idle, Lease lease)
    {
        if (StillHolds(held, lease))
        {
            if (Stopwatch.GetElapsedTime(lease.Taken).TotalMilliseconds >= LONGEST_HOLD_MILLISECONDS)
                YieldSlot(slots, held, lease);
            else
                KeepSlotIdle(slots, held, idle, (lease, Stopwatch.GetTimestamp()));
        }
    }

    private static void YieldSlot(DatabaseSlots slots, HeldSlots held, Lease lease)
    {
        held.Yielded[lease.Slot] = Stopwatch.GetTimestamp();
        _ = UnlockSlot(slots, held, lease);
    }

    private static void KeepSlotIdle(DatabaseSlots slots, HeldSlots held, IdleSlots idle, (Lease Lease, long IdleSince) kept)
    {
        AddIdleSlot(idle, kept);
        if (idle.SweepTurn.Wait(0))
            _ = UnlockOverdueSlots(slots, held, idle);
    }

    private static void AddIdleSlot(IdleSlots idle, (Lease Lease, long IdleSince) kept)
    {
        idle.Queue.Enqueue(kept);
        idle.Permits.Release();
    }

    private static async Task UnlockOverdueSlots(DatabaseSlots slots, HeldSlots held, IdleSlots idle)
    {
        var sweeping = true;
        while (sweeping)
        {
            await Task.Delay(LONGEST_IDLE_MILLISECONDS);
            foreach (var lease in TakeOverdueSlots(idle))
                await UnlockSlot(slots, held, lease);
            idle.SweepTurn.Release();
            sweeping = !idle.Queue.IsEmpty && idle.SweepTurn.Wait(0);
        }
    }

    private static List<Lease> TakeOverdueSlots(IdleSlots idle)
    {
        var overdue = new List<Lease>();
        var fresh = false;
        while (!fresh && idle.Permits.Wait(0) && idle.Queue.TryDequeue(out var kept))
        {
            fresh = Stopwatch.GetElapsedTime(kept.IdleSince).TotalMilliseconds < LONGEST_IDLE_MILLISECONDS;
            if (fresh)
                AddIdleSlot(idle, kept);
            else
                overdue.Add(kept.Lease);
        }
        return overdue;
    }

    private static async Task UnlockSlot(DatabaseSlots slots, HeldSlots held, Lease lease)
    {
        await held.ConnectionTurn.WaitAsync();
        try
        {
            if (StillHolds(held, lease))
            {
                held.Leases.TryRemove(lease.Slot, out _);
                var connection = await GetOrOpenConnection(slots, held);
                await using var command = held.Leases.IsEmpty
                    ? new NpgsqlCommand("select pg_advisory_unlock_all()", connection)
                    : UnlockCommand(slots, lease, connection);
                await command.ExecuteNonQueryAsync();
                if (held.Leases.IsEmpty && held.Connection.TryRemove(slots.Name, out _))
                    await connection.DisposeAsync();
            }
        }
        catch (Exception)
        {
            ForgetConnection(slots, held);
        }
        finally
        {
            held.ConnectionTurn.Release();
        }
    }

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

    private static void ForgetConnection(DatabaseSlots slots, HeldSlots held)
    {
        held.Leases.Clear();
        if (held.Connection.TryRemove(slots.Name, out var lost))
            _ = DiscardConnection(lost);
    }

    private static async Task DiscardConnection(Lazy<Task<NpgsqlConnection>> lost)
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
        }
    }

    /// <summary>Slot of this process, with the time it was taken.</summary>
    private sealed record Lease(int Slot, long Taken);

    /// <summary>Slots of a turn: their database, name and number.</summary>
    // A slot is an advisory lock.
    private sealed record DatabaseSlots(NpgsqlDataSource Database, string Name, int Width);

    /// <summary>Connection of this process, the turn to use it, its slots, and those given back lately.</summary>
    private sealed record HeldSlots(
        SemaphoreSlim ConnectionTurn,
        ConcurrentDictionary<string, Lazy<Task<NpgsqlConnection>>> Connection,
        ConcurrentDictionary<int, long> Leases,
        ConcurrentDictionary<int, long> Yielded
    );

    /// <summary>Idle slots of this process, a permit for each, and the turn to sweep them.</summary>
    private sealed record IdleSlots(
        ConcurrentQueue<(Lease Lease, long IdleSince)> Queue,
        SemaphoreSlim Permits,
        SemaphoreSlim SweepTurn
    );
}
