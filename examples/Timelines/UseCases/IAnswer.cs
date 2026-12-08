namespace Timelines.UseCases;

/// <summary>The answer of a use case that requires something before it acts.</summary>
public interface IAnswer<TOutcome>
{
    /// <summary>The answer that is the refusal where the requirement fails; the first requirement that fails wins.</summary>
    IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal);

    /// <summary>The outcome of the action where every requirement holds, and else the refusal, the action left unrun.</summary>
    Task<TOutcome> Then(Func<Task<TOutcome>> action);
}
