using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>Reports a method that is handed what it gives back and whose name repeats that, the change left out.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EchoingMethodRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA4006",
        "A method that gives back what it is handed names the change",
        "'{0}' repeats what its signature says. Name what happens to the argument by a participle, as blueprint.Imprinted(memory) does.",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Method);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var method = (IMethodSymbol)context.Symbol;
        var result = Awaited(method.ReturnType);
        if (method.Name == Noun(result)
            && method.Parameters.Any(parameter =>
                SymbolEqualityComparer.Default.Equals(parameter.Type, result)
            )
        )
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, method.Locations[0], method.Name)
            );
    }

    /// <summary>What the caller holds once the task is done, the result itself where there is none.</summary>
    private static ITypeSymbol Awaited(ITypeSymbol result) =>
        result is INamedTypeSymbol { Name: "Task" or "ValueTask", Arity: 1 } task
            ? task.TypeArguments[0]
            : result;

    /// <summary>The name, an interface's without its I.</summary>
    private static string Noun(ITypeSymbol symbol) =>
        symbol.TypeKind == TypeKind.Interface && symbol.Name.StartsWith("I", StringComparison.Ordinal)
            ? symbol.Name.Substring(1)
            : symbol.Name;
}
