using System.Runtime.CompilerServices;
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
    private readonly AsyncLocal<StrongBox<bool>> heldTurn = new();

    public Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work) =>
        heldTurn.Value is { Value: true }
            ? work()
            : inner.Run(() => RunMarkingHeldTurn(work));

    /// <summary>The work, run while this flow of work holds a turn that ends with it.</summary>
    private async Task<TOutcome> RunMarkingHeldTurn<TOutcome>(Func<Task<TOutcome>> work)
    {
        var turn = new StrongBox<bool>(true);
        heldTurn.Value = turn;
        try
        {
            return await work();
        }
        finally
        {
            // The mark is shared by every task that carries it along, so ending it ends the turn for all of them.
            turn.Value = false;
        }
    }
}
