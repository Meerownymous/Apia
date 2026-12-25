namespace ResourcePlanning.UseCases;

/// <summary>Use case made of a function.</summary>
public sealed class AsUseCase<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> requestAsOutcome)
    : UseCaseEnvelope<TRequest, TOutcome>(requestAsOutcome);
