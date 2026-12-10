namespace Timelines.UseCases;

/// <summary>A use case that runs as the given function does.</summary>
public abstract class UseCaseEnvelope<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> inner) : IUseCase<TRequest, TOutcome>
{
    /// <summary>The use case that answers as the one given.</summary>
    public UseCaseEnvelope(IUseCase<TRequest, TOutcome> inner) : this(inner.Run){ }

    /// <summary>A use case that answers through the answer it is handed, open at the start.</summary>
    public UseCaseEnvelope(Func<TRequest, IAnswer<TOutcome>, Task<TOutcome>> inner)
        : this(request =>
            inner(
                request,
                new UnrefusedAnswer<TOutcome>()
            )
        ) { }

    public async Task<TOutcome> Run(TRequest request) => await inner(request);
}
