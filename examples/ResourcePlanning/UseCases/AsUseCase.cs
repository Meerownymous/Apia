namespace ResourcePlanning.UseCases;

/// <summary>A use case that runs as the given function does.</summary>
public sealed class AsUseCase<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> requestAsOutcome)
    : UseCaseEnvelope<TRequest, TOutcome>(requestAsOutcome);
