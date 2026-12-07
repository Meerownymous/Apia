namespace Timelines.UseCases;

/// <summary>
/// Envelope for UseCase
/// </summary>
public abstract class UseCaseEnvelope<TRequest, TOutcome> : IUseCase<TRequest, TOutcome>
{
    private readonly IUseCase<TRequest, TOutcome> inner;

    /// <summary>The use case that answers as the one given.</summary>
    public UseCaseEnvelope(IUseCase<TRequest, TOutcome> inner) => this.inner = inner;

    public Task<TOutcome> Run(TRequest request) => inner.Run(request);
}
