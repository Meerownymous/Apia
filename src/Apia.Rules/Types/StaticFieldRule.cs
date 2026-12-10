using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports a static field, and a static property that keeps its value in one; a constant passes.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StaticFieldRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1012",
        "A class has no static field",
        "'{0}' is shared by every instance. Hand the instances one object that holds it, or make a value that never changes a const.",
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

    private void Analyze(SymbolAnalysisContext context)
    {
        foreach (var member in ((INamedTypeSymbol)context.Symbol).GetMembers())
            if (member is IFieldSymbol { IsStatic: true, IsConst: false } field)
                Report(context, field.AssociatedSymbol ?? field);
    }

    private void Report(SymbolAnalysisContext context, ISymbol member) =>
        context.ReportDiagnostic(
            Diagnostic.Create(descriptor, member.Locations[0], member.Name)
        );
}
