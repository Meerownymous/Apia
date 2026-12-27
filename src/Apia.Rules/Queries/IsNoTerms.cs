using Microsoft.CodeAnalysis;

namespace Apia.Rules.Queries;

/// <summary>Whether a class is the NoTerms of Apia.</summary>
public sealed class IsNoTerms(ITypeSymbol symbol) : IFact
{
    public bool Holds() => symbol.OriginalDefinition.ToDisplayString() == "Apia.Query.NoTerms<TQuery>";
}
