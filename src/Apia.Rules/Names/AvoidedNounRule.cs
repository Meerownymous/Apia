using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>Reports a type whose name ends in Handler, Producer or Factory.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AvoidedNounRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA4007",
        "A type is not named Handler, Producer or Factory",
        "'{0}' ends in '{1}', a word that names a role and leaves open what the object is. Name it for what it is: the noun of its interface, with what sets it apart in front.",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private readonly ImmutableArray<string> avoidedNouns = ImmutableArray.Create("Handler", "Producer", "Factory");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        foreach (var noun in avoidedNouns.Where(noun => type.Name.EndsWith(noun, System.StringComparison.Ordinal)))
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, type.Locations[0], type.Name, noun)
            );
    }
}
