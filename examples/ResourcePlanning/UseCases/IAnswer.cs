namespace ResourcePlanning.UseCases;

/// <summary>Answer to a request that has requirements.</summary>
// If a requirement is not met, it is a refusal. Otherwise it is the outcome of an action.
public interface IAnswer<TOutcome>
{
    /// <summary>This answer with one more requirement.</summary>
    // If several requirements are not met, you get the refusal of the first one.
    IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal);

    /// <summary>Outcome of the action, or the refusal if a requirement is not met.</summary>
    Task<TOutcome> Then(Func<Task<TOutcome>> action);
}
