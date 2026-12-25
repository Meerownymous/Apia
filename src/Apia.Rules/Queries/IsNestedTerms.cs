using Microsoft.CodeAnalysis;

namespace Apia.Rules.Queries;

/// <summary>The fact that something is a record named Terms inside another declaration.</summary>
public sealed class IsNestedTerms(ITypeSymbol symbol) : IFact
{
    public bool Holds() =>
        // Roslyn gives null as the container of a type that is not nested.
#pragma warning disable STRICT1016
        symbol.IsRecord && symbol.Name == "Terms" && symbol.ContainingType is not null;
#pragma warning restore STRICT1016
}
