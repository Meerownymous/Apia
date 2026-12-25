using Apia.Memory.Blueprint;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>Memories at one place, where a later memory finds what an earlier one committed.</summary>
// Only the Ram memories always start empty.
public interface ITheoryMemory
{
    /// <summary>A new memory of the blueprints at this place.</summary>
    IMemory Memory(params IBlueprint[] blueprints);
}
