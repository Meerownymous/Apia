using System.Collections.Immutable;

namespace Apia.File;

/// <summary>The commit log of a directory, as far as its frames are whole.</summary>
public sealed record LogState(
    string Log,
    long Generation,
    long Sequence,
    long Length,
    int ChangeCount,
    ImmutableDictionary<string, EntityLog> EntityLogs,
    ImmutableList<string> WaitingSteps
);
