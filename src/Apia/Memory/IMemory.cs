using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>The store of one bounded context, handed out as its two sides: a recall for reading use cases, branches for writing ones.</summary>
public interface IMemory
{
    /// <summary>What this memory gives back, for a use case that only reads.</summary>
    IRecall Recall();

    /// <summary>Where writing into this memory starts, for a use case that writes.</summary>
    IBranches Branches();
}
