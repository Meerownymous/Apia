namespace Apia.Memory.Store;

/// <summary>
/// A semaphore inside this process: work waits for a permit, runs, and gives the permit back, so as
/// many pieces of work run at once as the semaphore has permits. With a single permit they run one
/// after another, and each one finds the stores as the piece of work before it left them. A memory held
/// in this process has no file and no database to take, so this semaphore is the whole of what orders
/// its work.
/// </summary>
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
