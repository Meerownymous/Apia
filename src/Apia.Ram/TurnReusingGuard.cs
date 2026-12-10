using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>
/// The given guard, running work that is started within a turn of its own on that turn and taking no further one.
/// </summary>
/// <remarks>
/// Work counts as started within a turn where it inherits the execution context of the work holding it, a task the work
/// starts included, and such a task runs on the turn for as long as it runs, whether or not the turn has ended.
/// </remarks>
public sealed class TurnReusingGuard(IGuard inner) : IGuard
{
    private readonly AsyncLocal<bool> holding = new();

    public Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work) =>
        holding.Value
            ? work()
            : inner.Run(async () =>
            {
                holding.Value = true;
                return await work();
            });
}
