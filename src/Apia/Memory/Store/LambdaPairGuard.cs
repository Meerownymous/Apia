namespace Apia.Memory.Store;

/// <summary>A guard with one function that takes a turn and another that gives it back.</summary>
public sealed class LambdaPairGuard(Func<Task> turn, Action giveBack) : IGuard
{
    // The work runs unwrapped, so a turn allocates nothing: every read of a memory in the process takes one.
    public async Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work)
    {
        await turn();
        try
        {
            return await work();
        }
        finally
        {
            giveBack();
        }
    }
}
