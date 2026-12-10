namespace Timelines.UseCases;

/// <summary>A use case that runs as the given function does.</summary>
public sealed class AsUseCase<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> inner)
    : UseCaseEnvelope<TRequest, TOutcome>(inner);
