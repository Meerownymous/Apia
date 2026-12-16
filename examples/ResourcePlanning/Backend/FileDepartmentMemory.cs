using Apia.File;
using Apia.Memory;
using Apia.Query;

namespace ResourcePlanning.Backend;

/// <summary>A department kept in files under one directory, which answers queries through the given warps.</summary>
public sealed class FileDepartmentMemory(string directory, IWarps warps) : MemoryEnvelope(
    new FileMemory(
        directory,
        warps,
        new DepartmentBlueprint()
    )
)
{
    /// <summary>A department kept in files under the directory, whose queries answer by themselves.</summary>
    public FileDepartmentMemory(string directory) : this(directory, new EmptyWarps()) { }
}
