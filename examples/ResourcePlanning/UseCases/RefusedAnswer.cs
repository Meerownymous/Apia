namespace ResourcePlanning.UseCases;

/// <summary>A refused answer: it is the refusal.</summary>
public sealed class RefusedAnswer<TOutcome>(TOutcome refusal)
    : AnswerEnvelope<TOutcome>(
        (_, _) => new RefusedAnswer<TOutcome>(refusal),
        _ => Task.FromResult(refusal)
    );
