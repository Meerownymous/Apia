namespace ResourcePlanning.UseCases;

/// <summary>Answer to a request with requirements.</summary>
// A refusal if a requirement is not met, otherwise the outcome of an action.
public interface IAnswer<TOutcome>
{
    /// <summary>This answer with one more requirement.</summary>
    // The refusal of the first unmet requirement counts.
    IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal);

    /// <summary>Outcome of the action, or the refusal if a requirement is not met.</summary>
    Task<TOutcome> Then(Func<Task<TOutcome>> action);
}
