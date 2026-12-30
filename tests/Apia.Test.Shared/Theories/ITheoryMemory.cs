using Apia.Memory.Blueprint;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>Memories in one place, where a later memory finds what an earlier one committed.</summary>
// Only the Ram memories always start empty.
public interface ITheoryMemory
{
    /// <summary>New memory of the blueprints in this place.</summary>
    IMemory Memory(params IBlueprint[] blueprints);
}
