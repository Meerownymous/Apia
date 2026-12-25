using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Empty memories in this process.</summary>
// Each memory asks every query twice, to find answers that change by themselves.
public sealed class FreshRamMemories(Func<IMemory> ramMemory)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            ramMemory()
        )
    );
