using System.Runtime.CompilerServices;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// A turn in this process that many callers share; a sole holder waits for them, and whoever arrives behind it
/// waits for it.
/// </summary>
/// <param name="arrivals">The permit every caller passes on its way in, which a sole holder keeps.</param>
/// <param name="room">The permit the sharers hold together, which a sole holder takes alone.</param>
public sealed class SharedProcessGuard(SemaphoreSlim arrivals, SemaphoreSlim room) : IGuard
{
    private readonly SemaphoreSlim counting = new(1, 1);
    private readonly StrongBox<int> sharers = new();

    public async Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work)
    {
        await Entered();
        try
        {
            return await work();
        }
        finally
        {
            await Left();
        }
    }

    private async Task Entered()
    {
        // A sole holder keeps the arrivals, so a sharer that comes after it waits here.
        await arrivals.WaitAsync();
        arrivals.Release();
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

    private async Task Left()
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
