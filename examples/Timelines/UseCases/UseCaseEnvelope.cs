using Apia.Memory.Branch.Commit;

namespace Timelines.UseCases;

/// <summary>
/// Envelope for UseCase
/// </summary>
public abstract class UseCaseEnvelope<TRequest, TOutcome> : IUseCase<TRequest, TOutcome>
{
    private readonly Func<TRequest, Task<TOutcome>> inner;

    /// <summary>The use case that answers as the one given.</summary>
    public UseCaseEnvelope(Func<TRequest, Task<TOutcome>> inner) => this.inner = inner;

    /// <summary>The use case that answers as the one given.</summary>
    public UseCaseEnvelope(IUseCase<TRequest, TOutcome> inner) : this(inner.Run){ }

    /// <summary>A use case that writes: its body ends in the answer it is handed.</summary>
    public UseCaseEnvelope(Func<Stale, TOutcome> stale, Func<TRequest, IAnswer<TOutcome>, Task<TOutcome>> inner)
        : this(request =>
            inner(
                request,
                new OpenAnswer<TOutcome>(stale)
            )
        ) { }

    public async Task<TOutcome> Run(TRequest request) => await inner(request);
}
