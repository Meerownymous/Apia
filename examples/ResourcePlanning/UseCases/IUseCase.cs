namespace ResourcePlanning.UseCases;

/// <summary>Work that turns a request into an outcome.</summary>
public interface IUseCase<in TRequest, TOutcome>
{
    /// <summary>Outcome of the request.</summary>
    Task<TOutcome> Run(TRequest request);
}
