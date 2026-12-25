using Apia.Memory;
using Apia.File;
using Apia.Query;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in a new directory, whose memories have what an earlier one committed there.</summary>
public sealed class FileTheoryMemory : TheoryMemoryEnvelope
{
    /// <summary>A theory memory without warps.</summary>
    public FileTheoryMemory()
        : this(
            new Lazy<string>(Fresh)
        )
    {
    }

    /// <summary>A theory memory that answers queries through the given warps.</summary>
    public FileTheoryMemory(IWarps warps)
        : this(
            new Lazy<string>(Fresh),
            warps
        )
    {
    }

    private FileTheoryMemory(Lazy<string> directory)
        : base(blueprints =>
            new DeterminismVerifyingMemory(
                new FileMemory(directory.Value, blueprints)
            )
        )
    {
    }

    private FileTheoryMemory(Lazy<string> directory, IWarps warps)
        : base(blueprints =>
            new DeterminismVerifyingMemory(
                new FileMemory(directory.Value, warps, blueprints)
            )
        )
    {
    }

    /// <summary>The path of a new directory for temporary files.</summary>
    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
}
