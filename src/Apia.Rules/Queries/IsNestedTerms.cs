using Microsoft.CodeAnalysis;

namespace Apia.Rules.Queries;

/// <summary>The fact that the symbol is a record named Terms, nested in another one.</summary>
public sealed class IsNestedTerms(ITypeSymbol symbol) : IFact
{
    public bool Holds() =>
        // Roslyn answers null for the container of what is nested in nothing.
#pragma warning disable STRICT1016
        symbol.IsRecord && symbol.Name == "Terms" && symbol.ContainingType is not null;
#pragma warning restore STRICT1016
}
