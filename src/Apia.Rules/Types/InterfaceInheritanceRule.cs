using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports an interface that inherits another interface.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class InterfaceInheritanceRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA1004",
        "An interface inherits no interface",
        "'{0}' inherits '{1}'. An interface stands alone: declare the members it needs itself, and let a class that needs both shapes decorate one with the other.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind != TypeKind.Interface)
            return;
        foreach (var inherited in type.Interfaces)
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, type.Locations[0], type.Name, inherited.Name)
            );
    }
}
