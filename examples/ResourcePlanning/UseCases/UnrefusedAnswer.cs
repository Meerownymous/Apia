namespace ResourcePlanning.UseCases;

/// <summary>An answer that nothing has refused.</summary>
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
