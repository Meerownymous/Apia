namespace Timelines.UseCases;

/// <summary>Answers as the given <see cref="IAnswer{TOutcome}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class AnswerEnvelope<TOutcome>(IAnswer<TOutcome> inner) : IAnswer<TOutcome>
{
    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal) => inner.Require(holds, refusal);

    public Task<TOutcome> Then(Func<Task<TOutcome>> action) => inner.Then(action);
}
