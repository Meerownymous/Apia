using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>
/// The store of one bounded context, composed once and handed out as its two sides: what is taken out
/// of it, and where what goes into it starts. One memory per bounded context, one transaction per
/// memory.
/// <para>
/// A use case is given one side and states by that which of them it is: <see cref="Recall"/> to one
/// that only reads, <see cref="Branches"/> to one that writes, so a writing use case has no read its
/// commit cannot protect — see docs/adr/0007-writing-has-its-own-entry.md.
/// </para>
/// </summary>
public interface IMemory
{
    /// <summary>What this memory gives back, for a use case that only reads.</summary>
    IRecall Recall();

    /// <summary>Where writing into this memory starts, for a use case that writes.</summary>
    IBranches Branches();
}
