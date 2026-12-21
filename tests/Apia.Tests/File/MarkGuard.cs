using Apia.Memory.Store;

namespace Apia.Tests.File;

/// <summary>A guard that opens a reader's mark at the path with each turn, and keeps it open.</summary>
public sealed class MarkOpeningGuard(string markPath, List<FileStream> marks)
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
