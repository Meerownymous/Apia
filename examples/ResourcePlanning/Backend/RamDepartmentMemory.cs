using Apia.Memory;
using Apia.Ram;

namespace ResourcePlanning.Backend;

/// <summary>A department kept in the process.</summary>
public sealed class RamDepartmentMemory() : MemoryEnvelope(
    new RamMemory(
        new DepartmentBlueprint()
    )
);
