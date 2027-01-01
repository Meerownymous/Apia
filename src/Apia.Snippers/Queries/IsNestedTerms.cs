using Microsoft.CodeAnalysis;
using Snippers.Boilerplate;

namespace Apia.Snippers.Queries;

/// <summary>Whether a class is a record named Terms, nested in another class.</summary>
public sealed class IsNestedTerms(ITypeSymbol symbol) : FactEnvelope(() =>
    symbol.IsRecord && symbol.Name == "Terms" && symbol.ContainingSymbol.Kind == SymbolKind.NamedType
);
