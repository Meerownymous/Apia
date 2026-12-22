using Apia.Memory;
using Apia.Ram;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>A memory of the example entities in the process, which asks each query twice.</summary>
public sealed class VerifiedRamMemory()
    : MemoryEnvelope(
        new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        )
    );
