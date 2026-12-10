namespace Timelines.UseCases;

/// <summary>
/// Lambda as UseCase.
/// </summary>
public sealed class AsUseCase<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> inner)
    : UseCaseEnvelope<TRequest, TOutcome>(inner);
