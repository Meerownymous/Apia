using System.Runtime.CompilerServices;

namespace Apia.Ram;

/// <summary>The given change set, which keeps a task that ends when its latest publication does.</summary>
public sealed class PublicationNotingChangeSet(StrongBox<Task> publication, IWritingChangeSet inner)
    : WritingChangeSetEnvelope(
        inner.Stage,
        async () =>
        {
            var end = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Volatile.Write(ref publication.Value, end.Task);
            try
            {
                await inner.Publish();
            }
            finally
            {
                end.SetResult();
            }
        },
        inner.Discard
    );
