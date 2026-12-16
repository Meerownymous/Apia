namespace Apia_App;

/// <summary>A piece of work that answers a wish with one outcome.</summary>
public interface IUseCase<in TWish, TOutcome>
{
    /// <summary>The outcome of the work the wish asks for.</summary>
    Task<TOutcome> Run(TWish wish);
}
