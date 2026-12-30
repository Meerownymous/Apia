namespace ResourcePlanning.UseCases;

/// <summary>Answer that is already refused.</summary>
// More requirements and actions don't change it.
public sealed class RefusedAnswer<TOutcome>(TOutcome refusal)
    : AnswerEnvelope<TOutcome>(
        (_, _) => new RefusedAnswer<TOutcome>(refusal),
        _ => Task.FromResult(refusal)
    );
