using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>
/// Reports a public member that no interface defines, and a property an interface declares. Constructors, overrides,
/// tests, extension methods and the values of a record pass.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PublicMemberRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor descriptor = new(
        "APIA1010",
        "A public member is defined by an interface",
        "'{0}.{1}' is a getter or a public member no interface defines. Keep the value inside the object and give it the behaviour its caller needs, declared by the interface the class implements.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        foreach (var member in Offending(type))
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, member.Locations[0], type.Name, member.Name)
            );
    }

    private static IEnumerable<ISymbol> Offending(INamedTypeSymbol type) =>
        type.TypeKind switch
        {
            TypeKind.Interface => type.GetMembers()
                .OfType<IPropertySymbol>(),
            TypeKind.Class or TypeKind.Struct => Undefined(type),
            _ => Enumerable.Empty<ISymbol>()
        };

    /// <summary>The public members of a class or struct that its interfaces leave undefined.</summary>
    private static IEnumerable<ISymbol> Undefined(INamedTypeSymbol type)
    {
        var definedMembers = new HashSet<ISymbol>(
            Defined(type),
            SymbolEqualityComparer.Default
        );
        return Authored(type)
            .Where(member =>
                member.DeclaredAccessibility == Accessibility.Public && !member.IsImplicitlyDeclared && !member.IsOverride &&
                !definedMembers.Contains(member) && !IsExtension(member) && !IsTest(member)
            );
    }

    private static IEnumerable<ISymbol> Defined(INamedTypeSymbol type) =>
        type.AllInterfaces
            .SelectMany(contract => contract.GetMembers())
            .Select(type.FindImplementationForInterfaceMember)
            .OfType<ISymbol>();

    /// <summary>The members an author can add to a class or struct; of a record, the ones with behaviour.</summary>
    private static IEnumerable<ISymbol> Authored(INamedTypeSymbol type) =>
        type.IsRecord
            ? new AuthoredBehaviour(type)
            : type.GetMembers()
                .Where(member =>
                    member is IMethodSymbol { MethodKind: MethodKind.Ordinary } or IPropertySymbol or IFieldSymbol or IEventSymbol
                );

    private static bool IsExtension(ISymbol member) => member is IMethodSymbol { IsExtensionMethod: true };

    private static bool IsTest(ISymbol member) =>
        member.GetAttributes()
            .Select(attribute => attribute.AttributeClass)
            .OfType<INamedTypeSymbol>()
            .Any(attribute =>
                new Lineage(attribute)
                    .Any(ancestor => ancestor.ToDisplayString() == "Xunit.FactAttribute")
            );
}
