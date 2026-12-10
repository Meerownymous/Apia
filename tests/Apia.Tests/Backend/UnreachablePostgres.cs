using Apia.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;
using Xunit;

namespace Apia.Tests.Backend;

/// <summary>Postgres where this run reaches no database; asking it for a memory skips the test with the reason.</summary>
public sealed class UnreachablePostgres(string reason) : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => throw Skipped();

    public IMemory Memory<T>(IWarps warps, IStore<T> store) => throw Skipped();

    public IMemory Memory(IWarps warps, IContents contents) => throw Skipped();

    private SkipException Skipped() => new($"Postgres was not exercised: {reason}");
}
