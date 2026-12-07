using Apia.Memory;

namespace Timelines.Tests.Backend;

/// <summary>Memories of the timelines over one storage technique, each one with storage of its own.</summary>
public interface IFreshMemories
{
    /// <summary>A memory holding no timelines yet.</summary>
    IMemory Memory();
}
