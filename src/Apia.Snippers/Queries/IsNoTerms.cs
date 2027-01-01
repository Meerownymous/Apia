using Microsoft.CodeAnalysis;
using Snippers.Boilerplate;

namespace Apia.Snippers.Queries;

/// <summary>Whether a class is the NoTerms of Apia.</summary>
public sealed class IsNoTerms(ITypeSymbol symbol) : FactEnvelope(() =>
    symbol.OriginalDefinition.ToDisplayString() == "Apia.Query.NoTerms<TQuery>"
);
