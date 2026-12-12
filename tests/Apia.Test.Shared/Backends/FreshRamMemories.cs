using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Memories in the process, each one the given function makes, asking each query twice.</summary>
public sealed class FreshRamMemories(Func<IMemory> ramMemory)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            ramMemory()
        )
    );
