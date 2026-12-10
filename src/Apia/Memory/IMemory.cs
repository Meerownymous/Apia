using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>Entities kept, read through a recall and changed through branches.</summary>
public interface IMemory
{
    /// <summary>What this memory holds.</summary>
    IRecall Recall();

    /// <summary>The branches that change what this memory holds.</summary>
    IBranches Branches();
}
