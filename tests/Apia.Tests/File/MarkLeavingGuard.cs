using Apia.Memory.Store;

namespace Apia.Tests.File;

/// <summary>A guard whose turn comes once the last reader ahead of it has left its mark.</summary>
public sealed class MarkLeavingGuard(string markPath, List<FileStream> marks)
    : GuardEnvelope(
        new LambdaPairGuard(
            () =>
            {
                marks.Add(
                    new FileStream(markPath, FileMode.OpenOrCreate, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
                );
                return Task.CompletedTask;
            },
            () => { }
        )
    );
