using Apia.Memory.Store;

namespace Apia.Ram;

/// <summary>
/// The given guard, running work that is started within a turn of its own on that turn and taking no further one.
/// </summary>
/// <remarks>
/// Work counts as started within a turn where it inherits the execution context of the work holding it, a task the work
/// starts included. Such a task runs on the turn while the turn lasts, and takes a turn of the given guard once the
/// turn has ended.
/// </remarks>
public sealed class TurnReusingGuard(IGuard inner) : IGuard
{
    private readonly AsyncLocal<CancellationTokenSource> heldTurn = new();

    public Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work) =>
        heldTurn.Value is { IsCancellationRequested: false }
            ? work()
            : inner.Run(() => RunHolding(work));

    /// <summary>The work, run while this flow of work holds a turn that ends with it.</summary>
    private async Task<TOutcome> RunHolding<TOutcome>(Func<Task<TOutcome>> work)
    {
        using var turn = new CancellationTokenSource();
        heldTurn.Value = turn;
        try
        {
            return await work();
        }
        finally
        {
            // Cancelling marks the turn as ended, for every task that carries it along.
            await turn.CancelAsync();
        }
    }
}
