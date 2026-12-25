using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Backend;

/// <summary>A fresh memory whose posts are seldom written, the given feature noting the reads beneath the kept ones.</summary>
public sealed class SeldomWrittenPostMemory(IFreshMemories memories, IFeature notingFeature)
    : MemoryEnvelope(() =>
        AskedForPosts(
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
    /// <summary>The memory, asked for its posts once.</summary>
    private static IMemory AskedForPosts(IMemory memory)
    {
        // A feature meets the store of its entity on the first ask, so it notes the reads of the recall ahead of a commit's.
        memory.Recall()
            .Entities<Post>();
        return memory;
    }
}
