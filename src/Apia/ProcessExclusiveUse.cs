namespace Apia;

/// <summary>Sole use of this process, which is the whole of a memory held in it.</summary>
public sealed class ProcessExclusiveUse(SemaphoreSlim gate) : IExclusiveUse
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
