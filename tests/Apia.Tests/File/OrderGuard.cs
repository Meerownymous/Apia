using Apia.Memory.Store;

namespace Apia.Tests.File;

/// <summary>Guard that adds its name to a list when its turn begins.</summary>
public sealed class OrderGuard(string name, List<string> order)
    : GuardEnvelope(
        new LambdaGuard(work =>
        {
            order.Add(name);
            return work();
        })
    );
