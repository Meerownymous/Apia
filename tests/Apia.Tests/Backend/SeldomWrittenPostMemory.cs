using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Backend;

/// <summary>Memory whose posts are seldom written, with a feature that notes the reads of the stored posts.</summary>
// Reads answered by the kept entities are not noted.
public sealed class SeldomWrittenPostMemory(IFreshMemories memories, IFeature notingFeature)
    : MemoryEnvelope(() =>
        WithRecallAskedFirst(
            memories.Memory(
                new EmptyWarps(),
                [
                    notingFeature,
                    new SeldomWrittenFeature()
                ]
            )
        )
    )
{
    private static IMemory WithRecallAskedFirst(IMemory memory)
    {
        memory.Recall()
            .Entities<Post>();
        return memory;
    }
}
