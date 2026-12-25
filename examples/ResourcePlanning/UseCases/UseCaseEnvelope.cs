namespace ResourcePlanning.UseCases;

/// <summary>A use case that runs the given function.</summary>
public abstract class UseCaseEnvelope<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> requestAsOutcome) : IUseCase<TRequest, TOutcome>
{
    /// <summary>The use case that behaves as the given one.</summary>
    public UseCaseEnvelope(IUseCase<TRequest, TOutcome> inner) : this(inner.Run){ }

    /// <summary>A use case whose function starts with an answer that nothing has refused yet.</summary>
    public UseCaseEnvelope(Func<TRequest, IAnswer<TOutcome>, Task<TOutcome>> outcome)
        : this(request =>
            outcome(
                request,
                new UnrefusedAnswer<TOutcome>()
            )
        ) { }

    public async Task<TOutcome> Run(TRequest request) => await requestAsOutcome(request);
}
