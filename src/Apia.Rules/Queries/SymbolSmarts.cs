using Microsoft.CodeAnalysis;

namespace Apia.Rules.Queries;

/// <summary>Facts about a symbol: its full name, and whether it is the terms of a query.</summary>
public static class SymbolSmarts
{
    /// <summary>The name as namespace and metadata spell it: <c>Apia.Query.IAggregateWarp`2</c>.</summary>
    public static string NamespacedMetadataName(this INamedTypeSymbol symbol) =>
        $"{symbol.ContainingNamespace.ToDisplayString()}.{symbol.MetadataName}";

    /// <summary>Whether it is a record named Terms, nested in another one.</summary>
    public static bool IsNestedTerms(this ITypeSymbol symbol) =>
        // Roslyn answers null for the container of what is nested in nothing.
#pragma warning disable STRICT1016
        symbol.IsRecord && symbol.Name == "Terms" && symbol.ContainingType is not null;
#pragma warning restore STRICT1016
}
