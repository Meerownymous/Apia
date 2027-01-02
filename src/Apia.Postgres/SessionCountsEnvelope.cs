using Marten;

namespace Apia.Postgres;

/// <summary>Session counts that behave like the given ones.</summary>
public abstract class SessionCountsEnvelope(ISessionCounts inner) : ISessionCounts
{
    public Task Create() => inner.Create();

    public Task<long> Count<T>(IDocumentSession session) => inner.Count<T>(session);

    public void Raise<T>(IDocumentSession session) => inner.Raise<T>(session);
}
