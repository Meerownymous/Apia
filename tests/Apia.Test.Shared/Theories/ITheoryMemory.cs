using Apia.Memory.Blueprint;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>Memories at one place, where a later memory finds what an earlier one committed.</summary>
// Only Ram memories always start empty.
public interface ITheoryMemory
{
    /// <summary>New memory of the blueprints at this place.</summary>
    IMemory Memory(params IBlueprint[] blueprints);
}
