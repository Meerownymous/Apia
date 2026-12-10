using Apia.Memory.Blueprints;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>Memories at one location, which holds what they commit.</summary>
public interface ITheoryMemory
{
    /// <summary>A memory of the blueprint at this location.</summary>
    IMemory Memory(params IBlueprint[] blueprints);
}
