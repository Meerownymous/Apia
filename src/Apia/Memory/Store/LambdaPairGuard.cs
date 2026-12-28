namespace Apia.Memory.Store;

/// <summary>Guard made of one function that takes a turn and one that gives it back.</summary>
public sealed class LambdaPairGuard(Func<Task> turn, Action giveBack) : IGuard
{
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
