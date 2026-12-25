using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>A guard that notes in a list when its turn is taken and when it is given back.</summary>
public sealed class TurnOrderGuard(List<string> order)
    : GuardEnvelope(
        new LambdaPairGuard(
            () =>
            {
                order.Add("taken");
                return Task.CompletedTask;
            },
            () => order.Add("given back")
        )
    );
