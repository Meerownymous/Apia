using Marten;

namespace Apia.Postgres;

/// <summary>A table of commit counts that answers as the one given.</summary>
public abstract class CountTableEnvelope(ICountTable inner) : ICountTable
{
    public Task Create() => inner.Create();

    public Task<long> Count<T>(IDocumentSession session) => inner.Count<T>(session);

    public void Raise<T>(IDocumentSession session) => inner.Raise<T>(session);
}
