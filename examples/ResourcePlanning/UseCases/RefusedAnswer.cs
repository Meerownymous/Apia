namespace ResourcePlanning.UseCases;

/// <summary>A refused answer: it is the refusal.</summary>
public sealed class RefusedAnswer<TOutcome>(TOutcome refusal) : IAnswer<TOutcome>
{
    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal) => this;

    public Task<TOutcome> Then(Func<Task<TOutcome>> action) => Task.FromResult(refusal);
}
