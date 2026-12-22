using Apia.Memory.Store;

namespace Apia.Tests.File;

/// <summary>A guard that notes its name into the given order as its turn begins.</summary>
public sealed class OrderGuard(string name, List<string> order)
    : GuardEnvelope(
        new LambdaGuard(work =>
        {
            order.Add(name);
            return work();
        })
    );
