using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Empty memories, each with its own storage.</summary>
public interface IFreshMemories
{
    /// <summary>New memory without entities.</summary>
    IMemory Memory();
}
