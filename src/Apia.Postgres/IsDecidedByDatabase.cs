using Marten;
using Marten.Internal.Operations;
using Marten.Schema;
using Marten.Services;

namespace Apia.Postgres;

/// <summary>Whether the database is the only one that can still refuse the queued operations of the session.</summary>
public sealed class IsDecidedByDatabase(IDocumentSession session)
    : FactEnvelope(() =>
        session.Listeners.Count == 0
            && !session.PendingChanges.Streams()
                .Any()
            && session.PendingChanges.Operations()
                .All(operation => RunsAsIs(session, operation))
    )
{
    private static bool RunsAsIs(IDocumentSession session, IStorageOperation operation) =>
#pragma warning disable SNIP1022_ClassQuestion
        operation switch
        {
            ReadVerifyingOperation or RowLockingOperation or RowRestoringOperation or DirectUpsertOperation
                or IDocumentStorageOperation or IDeletion =>
                StandsAlone(
                    session.DocumentStore.Options.FindOrResolveDocumentType(operation.DocumentType)
                ),
            _ => operation is NoDataReturnedCall
        };
#pragma warning restore SNIP1022_ClassQuestion

    private static bool StandsAlone(IDocumentType mapping) =>
        mapping is { UseOptimisticConcurrency: false, ForeignKeys.Count: 0, Metadata.Revision.Enabled: false };
}
