using Apia.Memory;

namespace Timelines.Tests.Backend;

/// <summary>Memories of timelines, each with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>A memory holding no timelines yet.</summary>
    IMemory Memory();
}
