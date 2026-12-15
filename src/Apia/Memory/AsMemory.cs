using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>A memory of the given recall and branches.</summary>
public sealed class AsMemory(IRecall recall, IBranches branches)
    : MemoryEnvelope(
        () => recall,
        () => branches
    );
