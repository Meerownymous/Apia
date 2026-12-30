using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>Guard that notes in a list when its turn starts and when it ends.</summary>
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
