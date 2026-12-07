using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;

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

    public async Task<TOutcome> Run(TRequest request) => await inner(request);
}
