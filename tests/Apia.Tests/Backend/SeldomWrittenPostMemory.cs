using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>A fresh memory whose posts are seldom written, the given feature noting the reads that go past the kept ones.</summary>
public sealed class SeldomWrittenPostMemory(IFreshMemories memories, IFeature notingFeature)
    : MemoryEnvelope(() =>
        memories.Memory(
            new EmptyWarps(),
            [
                notingFeature,
                new SeldomWrittenFeature()
            ]
        )
    );
