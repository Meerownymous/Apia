using System.Runtime.CompilerServices;

namespace Apia.Ram;

/// <summary>Change set that keeps a task ending with its latest publication.</summary>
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
