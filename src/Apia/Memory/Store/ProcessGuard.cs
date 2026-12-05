namespace Apia.Memory.Store;

/// <summary>
/// A guard inside this process, letting as many pieces of work run at once as the semaphore has permits: one
/// for a memory that runs commits in turn, the width of the connection pool for Postgres.
/// </summary>
/// <param name="gate">The permits: <c>new SemaphoreSlim(20, 20)</c> lets twenty pieces of work run at once.</param>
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
