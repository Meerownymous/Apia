using System.Collections.Immutable;

namespace Apia.File;

/// <summary>
/// The commit log of a directory as far as its frames stand whole: the log file and its generation, the
/// sequence of its last commit, the bytes its whole frames reach to, how many entities they change, what it
/// holds of each entity, and the lines of the steps they leave waiting on readers.
/// </summary>
public sealed record LogState(
    string Log,
    long Generation,
    long Sequence,
    long Length,
    int ChangeCount,
    ImmutableDictionary<string, EntityLog> EntityLogs,
    ImmutableList<string> WaitingSteps
);
