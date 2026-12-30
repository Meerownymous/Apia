using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Empty memories in files, each in a new directory.</summary>
// Each memory asks every query twice, to find answers that change by themselves.
public sealed class FreshFileMemories(Func<string, IMemory> directoryAsMemory)
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            directoryAsMemory(
                Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}")
            )
        )
    );
