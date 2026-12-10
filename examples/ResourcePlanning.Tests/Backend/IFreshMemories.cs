using Apia.Memory;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Memories of departments, each with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>A memory of a department that holds nothing yet.</summary>
    IMemory Memory();
}
