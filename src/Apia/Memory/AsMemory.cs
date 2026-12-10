using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>The memory that reads through the given recall and writes through the given branches.</summary>
public sealed class AsMemory(IRecall recall, IBranches branches)
    : MemoryEnvelope(
        () => recall,
        () => branches
    );
