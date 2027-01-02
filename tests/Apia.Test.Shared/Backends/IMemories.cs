using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Several memories.</summary>
public interface IMemories
{
    /// <summary>One of the memories.</summary>
    IMemory Memory();
}
