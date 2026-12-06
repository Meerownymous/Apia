using System.Data;
using System.Data.Common;
using Apia;
using Apia.Identity;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using Marten.Services;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// One attempt at a commit in a serializable transaction, whose reads go out in the batch of its writes and
/// answer Stale where one has moved; it throws when the database refuses it, so compose it inside a
/// <see cref="PatientCommitStep"/>.
/// </summary>
public sealed class PostgresCommitStep(
    IDocumentStore store, IIdentities identities, IStoresIn<IDocumentSession> stores)
    : ICommitStep
{
    // Commits running at once rarely pick one record of a type among this many; measured in ADR-0019.
    private const int Spread = 64;

    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // The transaction belongs to this step, so whatever Marten writes lands only when this step commits it.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var session = store.LightweightSession(SessionOptions.ForTransaction(transaction));
        var outcome = await new StoreCommitStep(new PostgresStores(session, identities, stores), Spread)
            .Outcome(staged);
        // A stale outcome leaves the transaction uncommitted, and disposing it drops whatever the stores queued.
        return await outcome.Match(
            _ => Published(session, transaction),
            stale => Task.FromResult<OneOf<Committed, Stale>>(stale));
    }

    /// <summary>
    /// Committed once what the stores queued has gone out as one batch and the transaction has committed, or
    /// Stale naming every read the batch found moved.
    /// </summary>
    private static async Task<OneOf<Committed, Stale>> Published(IDocumentSession session, DbTransaction transaction)
    {
        try
        {
            await session.SaveChangesAsync();
        }
        catch (Exception refused) when (Named(refused).Any())
        {
            return new Stale(Named(refused).ToList());
        }
        await transaction.CommitAsync();
        return new Committed();
    }

    /// <summary>The moved reads the exception and every exception it wraps name.</summary>
    private static IEnumerable<Changed> Named(Exception thrown)
        => (thrown.Data[typeof(Changed)] as IReadOnlyCollection<Changed> ?? Array.Empty<Changed>())
            .Concat(Wrapped(thrown).SelectMany(Named));

    private static IEnumerable<Exception> Wrapped(Exception thrown)
        => thrown switch
        {
            AggregateException many => many.InnerExceptions,
            { InnerException: { } one } => new[] { one },
            _ => Array.Empty<Exception>()
        };
}
