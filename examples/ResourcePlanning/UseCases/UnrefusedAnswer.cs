namespace ResourcePlanning.UseCases;

/// <summary>An answer that no requirement has refused yet.</summary>
public sealed class UnrefusedAnswer<TOutcome>()
    : AnswerEnvelope<TOutcome>(
        (holds, refusal) =>
            holds
                ? new UnrefusedAnswer<TOutcome>()
                : new RefusedAnswer<TOutcome>(
                    refusal()
                ),
        action => action()
    );
