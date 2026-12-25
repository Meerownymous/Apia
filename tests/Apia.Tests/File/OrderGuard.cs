using Apia.Memory.Store;

namespace Apia.Tests.File;

/// <summary>A guard that adds its name to the given list when its turn begins.</summary>
public sealed class OrderGuard(string name, List<string> order)
    : GuardEnvelope(
        new LambdaGuard(work =>
        {
            order.Add(name);
            return work();
        })
    );
