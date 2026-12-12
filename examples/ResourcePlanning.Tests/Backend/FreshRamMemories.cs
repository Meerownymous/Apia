using Apia.Memory;
using ResourcePlanning.Backend;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Departments in the process.</summary>
public sealed class FreshRamMemories()
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            new RamDepartmentMemory()
        )
    );
