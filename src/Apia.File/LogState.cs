using System.Collections.Immutable;

namespace Apia.File;

/// <summary>The state of a commit log, up to its last complete frame.</summary>
public sealed record LogState(
    string Log,
    long Generation,
    long Sequence,
    long Length,
    int ChangeCount,
    ImmutableDictionary<string, EntityLog> EntityLogs,
    ImmutableList<string> WaitingSteps
);
