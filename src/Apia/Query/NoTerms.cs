namespace Apia.Query;

/// <summary>Terms of a query that has no values.</summary>
// The query type tells these terms apart from those of every other query.
#pragma warning disable SNIP1008_EmptyObject
public sealed record NoTerms<TQuery>;
#pragma warning restore SNIP1008_EmptyObject
