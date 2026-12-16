using Apia.Memory;
using Apia.Query;
using Apia.Ram;

namespace ResourcePlanning.Backend;

/// <summary>A department kept in the process, which answers queries through the given warps.</summary>
public sealed class RamDepartmentMemory(IWarps warps) : MemoryEnvelope(
    new RamMemory(
        warps,
        new DepartmentBlueprint()
    )
)
{
    /// <summary>A department kept in the process, whose queries answer by themselves.</summary>
    public RamDepartmentMemory() : this(new EmptyWarps()) { }
}
