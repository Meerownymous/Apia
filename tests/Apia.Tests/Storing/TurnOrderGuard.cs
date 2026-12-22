using Apia.Memory.Store;

namespace Apia.Tests.Storing;

/// <summary>A guard of two lambdas that note into the given order when its turn is taken and given back.</summary>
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
