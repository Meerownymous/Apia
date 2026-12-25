using Marten;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Services;

namespace Apia.Postgres;

/// <summary>The fact that only the database can still refuse the queued operations of the session.</summary>
public sealed class IsDecidedByDatabase(IDocumentSession session)
    : FactEnvelope(() =>
        // A listener may queue more operations at the end, and an event stream adds some of its own.
        session.Listeners.Count == 0
            && !session.PendingChanges.Streams()
                .Any()
            && session.PendingChanges.Operations()
                .All(operation => Decided(session, operation))
    )
{
    /// <summary>Whether Marten keeps this operation in its place and checks nothing after it ran.</summary>
    private static bool Decided(IDocumentSession session, IStorageOperation operation) =>
        // Marten tells its operations apart by their class alone.
#pragma warning disable STRICT1022
        operation switch
        {
            ReadVerifyingOperation or RowLockingOperation or RowRestoringOperation or DirectUpsertOperation
                or IDocumentStorageOperation or IDeletion =>
                StandsAlone(
                    session.DocumentStore.Options.FindOrResolveDocumentType(operation.DocumentType)
                ),
            _ => operation is NoDataReturnedCall
        };
#pragma warning restore STRICT1022

    /// <summary>Whether the documents refer to no other table and have no version that Marten compares.</summary>
    private static bool StandsAlone(IDocumentType mapping) =>
        mapping is { UseOptimisticConcurrency: false, ForeignKeys.Count: 0, Metadata.Revision.Enabled: false };
}
