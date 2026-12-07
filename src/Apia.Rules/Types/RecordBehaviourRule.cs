using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Warns of a record or record struct whose author wrote a method, an operator or a property with a body.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RecordBehaviourRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Descriptor = new(
        "APIA1009",
        "A record is pure data",
        "'{0}' is a record with behaviour. A record is pure data: make it a class that implements the interface its callers learn it by.",
        "Types",
        DiagnosticSeverity.Warning,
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
        if (type.IsRecord && new AuthoredBehaviour(type)
            .Any()
        )
            context.ReportDiagnostic(
                Diagnostic.Create(Descriptor, type.Locations[0], type.Name)
            );
    }
}
