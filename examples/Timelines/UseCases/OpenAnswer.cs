namespace Timelines.UseCases;

/// <summary>An answer without requirements.</summary>
public sealed class OpenAnswer<TOutcome> : IAnswer<TOutcome>
{
    public IAnswer<TOutcome> Require(bool holds, Func<TOutcome> refusal) =>
        holds
            ? this
            : new RefusedAnswer<TOutcome>(
                refusal()
            );

    public Task<TOutcome> Then(Func<Task<TOutcome>> action) => action();
}
