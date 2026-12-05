using Apia.File;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;
using Timelines.Identity;

namespace Timelines.Backend;

/// <summary>The timelines kept in files under one directory.</summary>
public sealed class FileTimelineMemory(string directory) : IMemory
{
    private readonly IMemory memory = new FileMemory(directory, new TimelineIdentities(), new EmptyWarps());

    public IRecall Recall() => memory.Recall();

    public IBranches Branches() => memory.Branches();
}
