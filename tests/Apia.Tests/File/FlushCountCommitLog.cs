using System.Runtime.CompilerServices;
using Apia.File;

namespace Apia.Tests.File;

/// <summary>A commit log that counts its flushes.</summary>
// The first flush waits until the test lets it end.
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
