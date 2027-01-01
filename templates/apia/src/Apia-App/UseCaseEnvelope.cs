namespace Apia_App;

/// <summary>Use case made of a function.</summary>
public abstract class UseCaseEnvelope<TWish, TOutcome>(Func<TWish, Task<TOutcome>> wishAsOutcome) : IUseCase<TWish, TOutcome>
{
    public Task<TOutcome> Run(TWish wish) => wishAsOutcome(wish);
}
