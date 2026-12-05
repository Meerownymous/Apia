using System.Data;
using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using Marten.Services;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// One attempt at a commit in a serializable transaction it holds itself, so only its own commit makes the write
/// real; it throws when the database refuses it, so compose it inside a <see cref="PatientCommitStep"/>.
/// </summary>
public sealed class PostgresCommitStep(IDocumentStore store, IStoresIn<IDocumentSession> stores) : ICommitStep
{
    // Commits running at once rarely pick one record of a type among this many; measured in ADR-0019.
    private const int Spread = 64;

    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await using var connection = store.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        // Held here, so a batch Marten retries after a refusal runs in the refused transaction and fails with it.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        await using var session = store.LightweightSession(SessionOptions.ForTransaction(transaction));
        var outcome = await new StoreCommitStep(new PostgresStores(session, stores), Spread).Outcome(staged);
        // A stale outcome stages nothing, so this saves only a committed outcome's writes.
        await session.SaveChangesAsync();
        await transaction.CommitAsync();
        return outcome;
    }
}
