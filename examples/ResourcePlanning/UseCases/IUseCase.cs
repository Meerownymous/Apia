namespace ResourcePlanning.UseCases;

/// <summary>A piece of work that answers a request with one outcome.</summary>
public interface IUseCase<in TRequest, TOutcome>
{
    /// <summary>Does what the request asks and answers what came of it.</summary>
    Task<TOutcome> Run(TRequest request);
}
