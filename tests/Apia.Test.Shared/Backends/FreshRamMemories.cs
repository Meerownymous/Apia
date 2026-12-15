using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Fresh memories in the process, which ask each query twice.</summary>
public sealed class FreshRamMemories(Func<IMemory> ramMemory)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            ramMemory()
        )
    );
