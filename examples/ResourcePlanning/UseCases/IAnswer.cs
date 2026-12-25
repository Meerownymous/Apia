namespace ResourcePlanning.UseCases;

/// <summary>The answer to a request that has requirements.</summary>
// If a requirement is not met, it is a refusal. Otherwise it is the outcome of an action.
public interface IAnswer<TOutcome>
{
    /// <summary>This answer with one more requirement.</summary>
    // If several requirements are not met, the refusal of the first one counts.
    IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal);

    /// <summary>The outcome of the action, or the refusal if a requirement is not met.</summary>
    // After a refusal, the action does not run.
    Task<TOutcome> Then(Func<Task<TOutcome>> action);
}
