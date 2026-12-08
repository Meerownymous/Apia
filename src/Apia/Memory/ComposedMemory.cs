using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>The memory that reads through the given recall and writes through the given branches.</summary>
public sealed class ComposedMemory(IRecall recall, IBranches branches)
    : MemoryEnvelope(
        () => recall,
        () => branches
    );
