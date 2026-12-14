using Microsoft.CodeAnalysis;

namespace Apia.Rules.Queries;

/// <summary>How a type is known across compilations.</summary>
public static class SymbolSmarts
{
    /// <summary>The type's name as its namespace and its metadata spell it: <c>Apia.Query.IAggregateWarp`2</c>.</summary>
    public static string QualifiedName(this INamedTypeSymbol type) =>
        $"{type.ContainingNamespace.ToDisplayString()}.{type.MetadataName}";
}
