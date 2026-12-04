using Apia.Memory;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Memories over one storage technique, each one a fresh one, one per theory row.</summary>
public interface ITheoryMemories
{
    /// <summary>
    /// A memory over this backend, with the given overrides and the identities every backend shares.
    /// Both of its sides come from one composition, so a commit through its write entry is visible
    /// through its recall. Every call composes a memory of its own, with storage of its own, so one
    /// test reads nothing another test wrote.
    /// </summary>
    IMemory Memory(IOverrides overrides);
}
