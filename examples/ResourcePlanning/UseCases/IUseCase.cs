namespace ResourcePlanning.UseCases;

/// <summary>Work that gives one outcome for a request.</summary>
public interface IUseCase<in TRequest, TOutcome>
{
    /// <summary>Outcome of the request.</summary>
    Task<TOutcome> Run(TRequest request);
}
