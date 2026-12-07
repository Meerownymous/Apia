namespace Timelines.UseCases;

/// <summary>
/// Lambda as UseCase.
/// </summary>
public sealed class AsUseCase<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> inner) : IUseCase<TRequest, TOutcome>
{
    public Task<TOutcome> Run(TRequest request) => inner(request);
}
