namespace ResourcePlanning.UseCases;

/// <summary>An answer that nothing has refused.</summary>
public sealed class UnrefusedAnswer<TOutcome> : IAnswer<TOutcome>
{
    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal) =>
        holds
            ? this
            : new RefusedAnswer<TOutcome>(
                refusal()
            );

    public Task<TOutcome> Then(Func<Task<TOutcome>> action) => action();
}
