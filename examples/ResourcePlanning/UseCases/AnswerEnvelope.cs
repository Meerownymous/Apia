namespace ResourcePlanning.UseCases;

/// <summary>Answer made of functions.</summary>
public abstract class AnswerEnvelope<TOutcome>(
    Func<bool, Func<TOutcome>, IAnswer<TOutcome>> requirementAsAnswer,
    Func<Func<Task<TOutcome>>, Task<TOutcome>> actionAsOutcome
)
    : IAnswer<TOutcome>
{
    public AnswerEnvelope(IAnswer<TOutcome> inner) : this(inner.Require, inner.Then) { }

    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal) => requirementAsAnswer(holds, refusal);

    public Task<TOutcome> Then(Func<Task<TOutcome>> action) => actionAsOutcome(action);
}
