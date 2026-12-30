using Apia.Memory;
using Apia.Ram;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Memory of the example entities in this process that asks every query twice.</summary>
// This way it finds answers that change by themselves.
public sealed class VerifiedRamMemory()
    : MemoryEnvelope(
        new DeterminismVerifyingMemory(new RamMemory(new ExampleBlueprint()))
    );
