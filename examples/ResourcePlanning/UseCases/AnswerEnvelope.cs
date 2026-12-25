namespace ResourcePlanning.UseCases;

/// <summary>An answer made of the given functions.</summary>
public abstract class AnswerEnvelope<TOutcome>(
    Func<bool, Func<TOutcome>, IAnswer<TOutcome>> requirementAsAnswer,
    Func<Func<Task<TOutcome>>, Task<TOutcome>> actionAsOutcome
)
    : IAnswer<TOutcome>
{
    /// <summary>The answer that behaves as the given one.</summary>
    public AnswerEnvelope(IAnswer<TOutcome> inner) : this(inner.Require, inner.Then) { }

    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal) => requirementAsAnswer(holds, refusal);

    public Task<TOutcome> Then(Func<Task<TOutcome>> action) => actionAsOutcome(action);
}
