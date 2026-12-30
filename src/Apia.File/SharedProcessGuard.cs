using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Turn in this process that many callers can have at the same time.</summary>
// If a caller needs the turn exclusively, it waits for the current callers, and later callers wait for it.
public sealed class SharedProcessGuard : GuardEnvelope
{
    public SharedProcessGuard(SemaphoreSlim arrivals, SemaphoreSlim room)
        : this(
            arrivals,
            room,
            new SemaphoreSlim(1, 1),
            new StrongBox<int>()
        )
    {
    }

    private SharedProcessGuard(SemaphoreSlim arrivals, SemaphoreSlim room, SemaphoreSlim counting, StrongBox<int> sharers)
        : base(
            new LambdaGuard(async work =>
            {
                await Enter(arrivals, room, counting, sharers);
                try
                {
                    await work();
                }
                finally
                {
                    await Leave(room, counting, sharers);
                }
            })
        )
    {
    }

    private static async Task Enter(
        SemaphoreSlim arrivals, SemaphoreSlim room, SemaphoreSlim counting, StrongBox<int> sharers
    )
    {
        await WaitForSoleHolder(arrivals);
        await counting.WaitAsync();
        try
        {
            if (sharers.Value == 0)
                await room.WaitAsync();
            sharers.Value++;
        }
        finally
        {
            counting.Release();
        }
    }

    private static async Task WaitForSoleHolder(SemaphoreSlim arrivals)
    {
        await arrivals.WaitAsync();
        arrivals.Release();
    }

    private static async Task Leave(SemaphoreSlim room, SemaphoreSlim counting, StrongBox<int> sharers)
    {
        await counting.WaitAsync();
        try
        {
            sharers.Value--;
            if (sharers.Value == 0)
                room.Release();
        }
        finally
        {
            counting.Release();
        }
    }
}
