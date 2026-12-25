using Apia.Memory.Store;

namespace Apia.Tests.File;

/// <summary>A guard that opens a mark file at each turn, as a reader does, and keeps it open.</summary>
public sealed class MarkGuard(string markPath, List<FileStream> marks)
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
