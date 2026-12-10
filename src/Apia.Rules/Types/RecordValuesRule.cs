using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>
/// Fails the build where a record or record struct holds an object of an interface the code declares, directly or as an
/// element; the interfaces of the System namespaces, among them the read-only collections, pass as values.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RecordValuesRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Descriptor = new(
        "APIA1011",
        "A record holds values",
        "'{0}' holds '{1}' as {2}, an interface and so an object with behaviour. A record holds values: hand it the values the object answers, or make '{0}' a class that implements the interface its callers learn it by.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (!type.IsRecord)
            return;
        foreach (var member in type.GetMembers().Where(IsHeld))
        {
            var held = Held(member);
            if (Behaving(held) is { } behaving)
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        Descriptor,
                        member.Locations[0],
                        type.Name,
                        member.Name,
                        behaving.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                    )
                );
        }
    }

    /// <summary>Whether the member is a property or field the record holds, its synthesized members excepted.</summary>
    private static bool IsHeld(ISymbol member) =>
        member is IPropertySymbol or IFieldSymbol && !member.IsStatic && member.CanBeReferencedByName &&
        member.Name != "EqualityContract";

    private static ITypeSymbol Held(ISymbol member) =>
        member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;

    /// <summary>The first interface of the code within the type, the type itself, its elements and its type arguments.</summary>
    private static ITypeSymbol? Behaving(ITypeSymbol type) =>
        type switch
        {
            { TypeKind: TypeKind.Interface } when !IsSystem(type.ContainingNamespace) => type,
            IArrayTypeSymbol array => Behaving(array.ElementType),
            INamedTypeSymbol named => named.TypeArguments
                .Select(Behaving)
                .FirstOrDefault(found => found is not null),
            _ => null
        };

    private static bool IsSystem(INamespaceSymbol? space) =>
        space is { IsGlobalNamespace: false } &&
        (space.Name == "System" && space.ContainingNamespace.IsGlobalNamespace || IsSystem(space.ContainingNamespace));
}
