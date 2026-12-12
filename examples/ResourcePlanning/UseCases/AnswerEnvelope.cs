namespace ResourcePlanning.UseCases;

/// <summary>An answer that answers as the one given.</summary>
public abstract class AnswerEnvelope<TOutcome>(IAnswer<TOutcome> inner) : IAnswer<TOutcome>
{
    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal) => inner.Require(holds, refusal);

    public Task<TOutcome> Then(Func<Task<TOutcome>> action) => inner.Then(action);
}
