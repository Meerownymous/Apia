using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The turns of two guards as one, the first taken ahead of the second.</summary>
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
