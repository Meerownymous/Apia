namespace Apia.Memory.Store;

/// <summary>A guard whose turns the given lambda takes and gives back around the work.</summary>
public sealed class LambdaGuard(Func<Func<Task>, Task> workAsTurn) : IGuard
{
    public async Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work)
    {
        var outcomes = new List<TOutcome>(1);
        await workAsTurn(async () => outcomes.Add(await work()));
        return outcomes.Single();
    }
}
