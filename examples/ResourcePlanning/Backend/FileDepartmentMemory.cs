using Apia.File;
using Apia.Memory;

namespace ResourcePlanning.Backend;

/// <summary>A department kept in files under one directory.</summary>
public sealed class FileDepartmentMemory(string directory) : MemoryEnvelope(
    new FileMemory(
        directory,
        new DepartmentBlueprint()
    )
);
