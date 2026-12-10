using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports a class or struct that implements no interface, where records that carry values and test classes pass.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class InterfaceRequiredRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA1003",
        "A class implements an interface",
        "'{0}' implements no interface. Every class implements an interface, and a record that implements none only carries values: give the class the interface its callers learn it by, or move the behaviour out of the record.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
            {
                var facts = Facts(start.Compilation);
                start.RegisterSymbolAction(symbol => Analyze(symbol, facts), SymbolKind.NamedType);
            }
        );
    }

    private static void Analyze(SymbolAnalysisContext context, ImmutableArray<INamedTypeSymbol> facts)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (IsInstanceType(type) && !Implements(type) && !CarriesOnlyValues(type) && !HoldsTests(type, facts))
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, type.Locations[0], type.Name)
            );
    }

    /// <summary>xunit's FactAttribute as the compilation references it, an empty array where it references none.</summary>
    private static ImmutableArray<INamedTypeSymbol> Facts(Compilation compilation) =>
        compilation.GetTypeByMetadataName("Xunit.FactAttribute") is { } fact
            ? ImmutableArray.Create(fact)
            : ImmutableArray<INamedTypeSymbol>.Empty;

    /// <summary>Whether the type is a class or struct its author wrote, static classes left out.</summary>
    private static bool IsInstanceType(INamedTypeSymbol type) =>
        type.TypeKind is TypeKind.Class or TypeKind.Struct && !type.IsStatic && !type.IsImplicitlyDeclared;

    /// <summary>Whether the type implements an interface, where a record's own equality counts for nothing.</summary>
    private static bool Implements(INamedTypeSymbol type) =>
        !type.AllInterfaces.IsEmpty &&
        (
            !type.IsRecord || new ChosenInterfaces(type, type.AllInterfaces)
                .Any()
        );

    /// <summary>Whether the type is a record whose author wrote no method, operator or property with a body.</summary>
    private static bool CarriesOnlyValues(INamedTypeSymbol type) =>
        type.IsRecord && !new AuthoredBehaviour(type)
            .Any();

    private static bool HoldsTests(INamedTypeSymbol type, ImmutableArray<INamedTypeSymbol> facts) =>
        !facts.IsEmpty &&
        type.GetMembers()
            .OfType<IMethodSymbol>()
            .SelectMany(method => method.GetAttributes())
            .Select(attribute => attribute.AttributeClass)
            .OfType<INamedTypeSymbol>()
            .Any(attribute =>
                new Lineage(attribute)
                    .Any(ancestor => facts.Contains(ancestor, SymbolEqualityComparer.Default))
            );
}
