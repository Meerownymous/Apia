using Microsoft.CodeAnalysis;

namespace Apia.Rules.Queries;

/// <summary>The name of the symbol as namespace and metadata spell it: <c>Apia.Query.IAggregateWarp`2</c>.</summary>
public sealed class NamespacedMetadataName(INamedTypeSymbol symbol) : IName
{
    public string Text() => $"{symbol.ContainingNamespace.ToDisplayString()}.{symbol.MetadataName}";
}
