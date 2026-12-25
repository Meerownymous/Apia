using Apia.Memory.Blueprint;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>Theory memory made of a function.</summary>
public abstract class TheoryMemoryEnvelope(Func<IBlueprint[], IMemory> blueprintsAsMemory) : ITheoryMemory
{
    public TheoryMemoryEnvelope(ITheoryMemory inner) : this(inner.Memory) { }

    public IMemory Memory(params IBlueprint[] blueprints) => blueprintsAsMemory(blueprints);
}
