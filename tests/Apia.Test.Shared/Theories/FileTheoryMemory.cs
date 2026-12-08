using Apia.Composition;
using Apia.File;
using Apia.Query;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in a fresh directory, whose memories hold what an earlier one committed there.</summary>
public sealed class FileTheoryMemory : TheoryMemoryEnvelope
{
    /// <summary>A theory memory whose memories answer every query by its own implementation.</summary>
    public FileTheoryMemory()
        : this(Fresh())
    {
    }

    /// <summary>A theory memory whose memories answer through the given warps.</summary>
    public FileTheoryMemory(IWarps warps)
        : this(Fresh(), warps)
    {
    }

    private FileTheoryMemory(string directory)
        : base(identities =>
            new FileMemory(directory, identities)
        )
    {
    }

    private FileTheoryMemory(string directory, IWarps warps)
        : base(identities =>
            new FileMemory(
                directory,
                new JoinedIdentities(identities),
                warps
            )
        )
    {
    }

    /// <summary>A directory of its own under the temporary path.</summary>
    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
}
