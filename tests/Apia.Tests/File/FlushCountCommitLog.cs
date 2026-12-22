using System.Runtime.CompilerServices;
using Apia.File;

namespace Apia.Tests.File;

/// <summary>A log that counts its flushes, the first one waiting until it is let go.</summary>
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
