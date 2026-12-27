using Apia.Memory;
using Apia.Memory.Blueprint;

namespace Apia.Test.Shared.Theories;

/// <summary>Memory of a blueprint in a theory memory.</summary>
public sealed class InBackendMemory(IBlueprint blueprint, ITheoryMemory backend)
    : MemoryEnvelope(() => backend.Memory(blueprint));
