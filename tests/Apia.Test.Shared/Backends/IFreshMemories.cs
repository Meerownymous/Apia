using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Memories, each with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>A memory that holds nothing yet.</summary>
    IMemory Memory();
}
