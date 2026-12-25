namespace ResourcePlanning.UseCases;

/// <summary>A piece of work that gives one outcome for a request.</summary>
public interface IUseCase<in TRequest, TOutcome>
{
    /// <summary>Does the work and gives its outcome.</summary>
    Task<TOutcome> Run(TRequest request);
}
