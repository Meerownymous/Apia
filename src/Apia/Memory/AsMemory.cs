using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>Memory made of a recall and a memorizing.</summary>
public sealed class AsMemory(IRecall recall, IMemorizing memorizing)
    : MemoryEnvelope(
        () => recall,
        () => memorizing
    );
