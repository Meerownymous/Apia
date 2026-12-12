using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Memories in files, each under a directory of its own, asking each query twice.</summary>
public sealed class FreshFileMemories(Func<string, IMemory> directoryAsMemory)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            directoryAsMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
            )
        )
    );
