namespace ResourcePlanning.UseCases;

/// <summary>A piece of work that answers a request with one outcome.</summary>
public interface IUseCase<in TRequest, TOutcome>
{
    /// <summary>The outcome of the work the request asks for.</summary>
    Task<TOutcome> Run(TRequest request);
}
