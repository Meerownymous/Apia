namespace Apia.Memory.Store;

/// <summary>A guard inside this process, letting as many pieces of work run at once as the semaphore has permits.</summary>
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
