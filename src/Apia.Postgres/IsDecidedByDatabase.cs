using Marten;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Services;

namespace Apia.Postgres;

/// <summary>The fact that the database alone can refuse what the session has queued.</summary>
public sealed class IsDecidedByDatabase(IDocumentSession session)
    : FactEnvelope(() =>
        // A listener may queue more behind the last operation, and an event stream brings operations of its own.
        session.Listeners.Count == 0
            && !session.PendingChanges.Streams()
                .Any()
            && session.PendingChanges.Operations()
                .All(operation => Decided(session, operation))
    )
{
    /// <summary>Whether Marten leaves the operation where it was queued, and compares nothing once it ran.</summary>
    private static bool Decided(IDocumentSession session, IStorageOperation operation) =>
        // Marten tells its operations apart by their class alone.
#pragma warning disable STRICT1022
        operation switch
        {
            ReadVerifyingOperation or RowLockingOperation or RowRestoringOperation or ChunkUpsertOperation
                or RestoringUpsertOperation or IDocumentStorageOperation or IDeletion =>
                StandsAlone(
                    session.DocumentStore.Options.FindOrResolveDocumentType(operation.DocumentType)
                ),
            _ => operation is NoDataReturnedCall
        };
#pragma warning restore STRICT1022

    /// <summary>Whether the documents refer to no other table, and Marten compares no version of them.</summary>
    private static bool StandsAlone(IDocumentType mapping) =>
        mapping is { UseOptimisticConcurrency: false, ForeignKeys.Count: 0, Metadata.Revision.Enabled: false };
}
