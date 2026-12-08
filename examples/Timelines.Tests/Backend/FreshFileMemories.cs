using Apia.Memory;
using Timelines.Backend;

namespace Timelines.Tests.Backend;

/// <summary>The timelines in files, each memory under a directory of its own.</summary>
public sealed class FreshFileMemories : IFreshMemories
{
    public IMemory Memory() =>
        new FileTimelineMemory(
            Path.Combine(Path.GetTempPath(), $"timelines-{Guid.NewGuid():N}")
        );
}
