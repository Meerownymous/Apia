namespace Apia_App;

/// <summary>Work that answers a wish with one outcome.</summary>
public interface IUseCase<in TWish, TOutcome>
{
    /// <summary>Outcome of the wish.</summary>
    Task<TOutcome> Run(TWish wish);
}
