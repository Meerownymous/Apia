using Apia.Memory.Blueprints;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory whose memories the given function makes.</summary>
public abstract class TheoryMemoryEnvelope(Func<IBlueprint[], IMemory> blueprintsAsMemory) : ITheoryMemory
{
    /// <summary>The theory memory that answers as the one given.</summary>
    public TheoryMemoryEnvelope(ITheoryMemory inner) : this(inner.Memory) { }

    public IMemory Memory(params IBlueprint[] blueprints) => blueprintsAsMemory(blueprints);
}
