using System.Runtime.CompilerServices;
using Apia.File;

namespace Apia.Tests.File;

/// <summary>Commit log that counts its flushes.</summary>
// The first flush waits for a signal.
public sealed class FlushCountCommitLog(StrongBox<int> flushes, TaskCompletionSource firstRuns, TaskCompletionSource firstLeaves)
    : CommitLogEnvelope(
        new FileCommitLog("never written"),
        async () =>
        {
            if (Interlocked.Increment(ref flushes.Value) == 1)
            {
                firstRuns.SetResult();
                await firstLeaves.Task;
            }
        }
    );
