using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports a class or struct that declares more than one interface, its base classes in source included.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class InterfaceCountRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Descriptor = new(
        "APIA1002",
        "A class implements at most one interface",
        "'{0}' implements {1} interfaces. A class implements at most one interface: split it into one class per interface, or decorate one with the other.",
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
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || type.AllInterfaces.Length < 2)
            return;
        var count = new ChosenInterfaces(
            type,
            SourceInterfaces(type)
        )
            .Count();
        if (count > 1)
            context.ReportDiagnostic(
                Diagnostic.Create(Descriptor, type.Locations[0], type.Name, count)
            );
    }

    /// <summary>The interfaces the type and its base classes in source declare, each once.</summary>
    private static IEnumerable<INamedTypeSymbol> SourceInterfaces(INamedTypeSymbol type) =>
        new Lineage(type)
            .TakeWhile(ancestor => ancestor.Locations.Any(location => location.IsInSource))
            .SelectMany(ancestor => ancestor.Interfaces)
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
}
