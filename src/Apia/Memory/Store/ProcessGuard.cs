namespace Apia.Memory.Store;

/// <summary>This process, taken alone, which is the whole of a memory held in it.</summary>
public sealed class ProcessGuard(SemaphoreSlim gate) : IGuard
{
    public async Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work)
    {
        await gate.WaitAsync();
        try
        {
            return await work();
        }
        finally
        {
            gate.Release();
        }
    }
}
