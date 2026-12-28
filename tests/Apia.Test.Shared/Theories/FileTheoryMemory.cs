using Apia.Memory;
using Apia.File;
using Apia.Query;

namespace Apia.Test.Shared.Theories;

/// <summary>Theory memory in a new directory, whose memories have what an earlier one committed there.</summary>
public sealed class FileTheoryMemory : TheoryMemoryEnvelope
{
    /// <summary>Theory memory without warps.</summary>
    public FileTheoryMemory()
        : this(new Lazy<string>(NewDirectoryPath))
    {
    }

    public FileTheoryMemory(IWarps warps)
        : this(
            new Lazy<string>(NewDirectoryPath),
            warps
        )
    {
    }

    private FileTheoryMemory(Lazy<string> directory)
        : base(blueprints =>
            new DeterminismVerifyingMemory(new FileMemory(directory.Value, blueprints))
        )
    {
    }

    private FileTheoryMemory(Lazy<string> directory, IWarps warps)
        : base(blueprints =>
            new DeterminismVerifyingMemory(new FileMemory(directory.Value, warps, blueprints))
        )
    {
    }

    private static string NewDirectoryPath() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
}
