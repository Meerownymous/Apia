using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;
using Apia.Ram;
using Timelines.Identity;

namespace Timelines.Backend;

/// <summary>The timelines kept in process: for tests and prototypes.</summary>
public sealed class RamTimelineMemory : IMemory
{
    private readonly IMemory memory = new RamMemory(new TimelineIdentities(), new EmptyWarps());

    public IRecall Recall() => memory.Recall();

    public IBranches Branches() => memory.Branches();
}
