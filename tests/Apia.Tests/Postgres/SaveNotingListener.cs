using Marten;
using Marten.Services;

namespace Apia.Tests.Postgres;

/// <summary>A listener that notes every document that a session has saved.</summary>
public sealed class SaveNotingListener(ICollection<object> saved) : DocumentSessionListenerBase
{
    public override Task AfterCommitAsync(IDocumentSession session, IChangeSet commit, CancellationToken token)
    {
        foreach (var document in commit.Updated)
            saved.Add(document);
        return Task.CompletedTask;
    }
}
