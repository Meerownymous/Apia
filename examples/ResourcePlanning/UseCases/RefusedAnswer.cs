namespace ResourcePlanning.UseCases;

/// <summary>Answer already refused.</summary>
// Further requirements and actions change nothing.
public sealed class RefusedAnswer<TOutcome>(TOutcome refusal)
    : AnswerEnvelope<TOutcome>(
        (_, _) => new RefusedAnswer<TOutcome>(refusal),
        _ => Task.FromResult(refusal)
    );
