using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Two guards as one, taking the turn of the first, then of the second.</summary>
public sealed class JoinedGuard(IGuard first, IGuard second)
    : GuardEnvelope(
        new LambdaGuard(work =>
            first.Run(() =>
                second.Run(async () =>
                {
                    await work();
                    return true;
                })
            )
        )
    );
