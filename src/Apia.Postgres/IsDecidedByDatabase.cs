using Marten;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Services;

namespace Apia.Postgres;

/// <summary>Whether only the database can still refuse the queued operations of the session.</summary>
public sealed class IsDecidedByDatabase(IDocumentSession session)
    : FactEnvelope(() =>
        // A listener may queue more operations at the end, and an event stream adds some of its own.
        session.Listeners.Count == 0
            && !session.PendingChanges.Streams()
                .Any()
            && session.PendingChanges.Operations()
                .All(operation => RunsInPlaceUnchecked(session, operation))
    )
{
    private static bool RunsInPlaceUnchecked(IDocumentSession session, IStorageOperation operation) =>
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

    private static bool StandsAlone(IDocumentType mapping) =>
        mapping is { UseOptimisticConcurrency: false, ForeignKeys.Count: 0, Metadata.Revision.Enabled: false };
}
