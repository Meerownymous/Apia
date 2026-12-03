namespace Apia;

/// <summary>A turn spanning one process, which is the whole of a memory held in process.</summary>
public sealed class ProcessTurn(SemaphoreSlim turn) : IHeldWork
{
    public async Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work)
    {
        await turn.WaitAsync();
        try
        {
            return await work();
        }
        finally
        {
            turn.Release();
        }
    }
}
