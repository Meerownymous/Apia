namespace Apia.Memory.Store;

/// <summary>Guard with a function that takes a turn before the work and gives it back afterwards.</summary>
public sealed class LambdaGuard(Func<Func<Task>, Task> workAsTurn) : IGuard
{
    public async Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work)
    {
        var outcomes = new List<TOutcome>(1);
        await workAsTurn(async () => outcomes.Add(await work()));
        return outcomes.Single();
    }
}
