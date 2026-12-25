using Apia.Memory;
using Apia.Ram;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>A memory of the example entities in this process, which asks every query twice.</summary>
// So it finds answers that change by themselves.
public sealed class VerifiedRamMemory()
    : MemoryEnvelope(
        new DeterminismVerifyingMemory(
            new RamMemory(new ExampleBlueprint())
        )
    );
