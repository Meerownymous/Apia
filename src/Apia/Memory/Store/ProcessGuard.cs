namespace Apia.Memory.Store;

/// <summary>
/// A guard inside this process: <c>new SemaphoreSlim(20, 20)</c> lets twenty pieces of work run at once.
/// </summary>
public sealed class ProcessGuard(SemaphoreSlim gate)
    : GuardEnvelope(
        new LambdaGuard(async work =>
        {
            await gate.WaitAsync();
            try
            {
                await work();
            }
            finally
            {
                gate.Release();
            }
        })
    );
