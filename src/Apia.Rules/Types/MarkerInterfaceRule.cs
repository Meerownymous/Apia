using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports an interface that declares no method, property or event.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MarkerInterfaceRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Descriptor = new(
        "APIA1006",
        "An interface declares members",
        "'{0}' declares no member. An interface promises behaviour: give it the members its callers use, or mark the type by what it carries.",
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
        if (type.TypeKind == TypeKind.Interface && !type.GetMembers()
            .Any(IsBehaviour)
        )
            context.ReportDiagnostic(
                Diagnostic.Create(Descriptor, type.Locations[0], type.Name)
            );
    }

    /// <summary>Whether the member is a method, property or event, which a constant or a nested type is not.</summary>
    private static bool IsBehaviour(ISymbol member) =>
        member is IMethodSymbol or IPropertySymbol or IEventSymbol;
}
