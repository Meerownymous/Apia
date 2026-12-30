namespace ResourcePlanning.UseCases;

/// <summary>Use case made of a function.</summary>
public abstract class UseCaseEnvelope<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> requestAsOutcome) : IUseCase<TRequest, TOutcome>
{
    public UseCaseEnvelope(IUseCase<TRequest, TOutcome> inner) : this(inner.Run){ }

    /// <summary>Use case made of a function, which gets an answer that nothing has refused yet.</summary>
    public UseCaseEnvelope(Func<TRequest, IAnswer<TOutcome>, Task<TOutcome>> outcome)
        : this(request =>
            outcome(
                request,
                new UnrefusedAnswer<TOutcome>()
            )
        ) { }

    public async Task<TOutcome> Run(TRequest request) => await requestAsOutcome(request);
}
