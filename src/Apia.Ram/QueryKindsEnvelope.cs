namespace Apia.Ram;

/// <summary>Query kinds that note and forget as the given functions do.</summary>
public abstract class QueryKindsEnvelope(Func<string, bool> noted, Action<string> forgotten) : IQueryKinds
{
    /// <summary>The query kinds that note and forget as the ones given.</summary>
    public QueryKindsEnvelope(IQueryKinds inner) : this(inner.Note, inner.Forget) { }

    public bool Note(string kind) => noted(kind);

    public void Forget(string kind) => forgotten(kind);
}
