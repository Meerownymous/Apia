using Apia.Composition;
using Apia.File;
using Apia.Query;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory in a fresh directory, whose memories hold what an earlier one committed there.</summary>
public sealed class FileTheoryMemory : TheoryMemoryEnvelope
{
    /// <summary>A theory memory whose memories answer every query by its own implementation.</summary>
    public FileTheoryMemory()
        : this(
            new Lazy<string>(Fresh)
        )
    {
    }

    /// <summary>A theory memory whose memories answer through the given warps.</summary>
    public FileTheoryMemory(IWarps warps)
        : this(
            new Lazy<string>(Fresh),
            warps
        )
    {
    }

    private FileTheoryMemory(Lazy<string> directory)
        : base(identities =>
            new FileMemory(directory.Value, identities)
        )
    {
    }

    private FileTheoryMemory(Lazy<string> directory, IWarps warps)
        : base(identities =>
            new FileMemory(
                directory.Value,
                new JoinedIdentities(identities),
                warps
            )
        )
    {
    }

    /// <summary>A directory of its own under the temporary path.</summary>
    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
}
