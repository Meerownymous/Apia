using Apia.Memory;
using ResourcePlanning.Backend;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Departments in files, each under a directory of its own.</summary>
public sealed class FreshFileMemories()
    : FreshMemoriesEnvelope(() =>
        new DeterminismVerifyingMemory(
            new FileDepartmentMemory(
                Path.Combine(Path.GetTempPath(), $"department-{Guid.NewGuid():N}")
            )
        )
    );
