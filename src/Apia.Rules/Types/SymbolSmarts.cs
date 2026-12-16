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

    /// <summary>The type's name as its namespace and its metadata spell it: <c>Apia.Query.IAggregateWarp`2</c>.</summary>
    public static string NamespacedMetadataName(this INamedTypeSymbol type) =>
        $"{type.ContainingNamespace.ToDisplayString()}.{type.MetadataName}";

    /// <summary>Whether the type is a record named Terms, nested in another type.</summary>
    public static bool IsNestedTerms(this ITypeSymbol type) =>
        type.IsRecord && type.Name == "Terms" && type.ContainingType is not null;

    /// <summary>Whether the assembly is the compilation itself, or came from neither a package nor the SDK.</summary>
    public static bool IsOfTheCode(this IAssemblySymbol assembly, Compilation compilation) =>
        SymbolEqualityComparer.Default.Equals(assembly, compilation.Assembly) ||
        compilation.GetMetadataReference(assembly) is PortableExecutableReference { FilePath: { } path } &&
        !IsDelivered(path.Replace('\\', '/'));

    /// <summary>Whether the assembly at the path came as a package or with the SDK.</summary>
    private static bool IsDelivered(string path) =>
        path.Contains("/.nuget/") || path.Contains("/packs/") || path.Contains("/shared/");
}
