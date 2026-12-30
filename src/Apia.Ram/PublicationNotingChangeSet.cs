namespace Apia.Ram;

/// <summary>Change set that keeps a task, which ends when its latest publication ends.</summary>
public sealed class PublicationNotingChangeSet(IReplaceableValue<Task> publication, IWritingChangeSet inner)
    : WritingChangeSetEnvelope(
        inner.Stage,
        async () =>
        {
            var end = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            publication.Replace(end.Task);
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
