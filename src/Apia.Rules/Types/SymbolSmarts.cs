using System.Linq;
using Microsoft.CodeAnalysis;

namespace Apia.Rules.Types;

/// <summary>Facts about a symbol: whether it is a test, publicly visible or documented.</summary>
public static class SymbolSmarts
{
    /// <summary>Whether the symbol is a method that xunit runs as a test.</summary>
    public static bool IsTest(this ISymbol member) =>
        member.GetAttributes()
            .Select(attribute => attribute.AttributeClass)
            .OfType<INamedTypeSymbol>()
            .Any(attribute =>
                new Lineage(attribute)
                    .Any(ancestor => ancestor.ToDisplayString() == "Xunit.FactAttribute")
            );

    /// <summary>Whether the type declares a test.</summary>
    public static bool HoldsTests(this INamedTypeSymbol type) =>
        type.GetMembers()
            .Any(member => member.IsTest());

    /// <summary>Whether the symbol is public, and so is every type around it.</summary>
    public static bool IsPubliclyVisible(this ISymbol symbol) =>
        symbol.DeclaredAccessibility == Accessibility.Public &&
        (symbol.ContainingType is null || symbol.ContainingType.IsPubliclyVisible());

    /// <summary>Whether the symbol carries a doc comment of any kind, an inheritdoc included.</summary>
    public static bool IsDocumented(this ISymbol symbol) =>
        !string.IsNullOrWhiteSpace(symbol.GetDocumentationCommentXml());
}
