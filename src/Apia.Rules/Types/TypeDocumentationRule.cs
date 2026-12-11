using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports a public type without a doc comment; a test class passes.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TypeDocumentationRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1014",
        "A public type carries a doc comment",
        "'{0}' has no doc comment. Describe the type in one sentence, by itself: what it is and how it behaves.",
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
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.IsPubliclyVisible() && !type.IsImplicitlyDeclared && !type.IsDocumented() && !type.HoldsTests())
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, type.Locations[0], type.Name)
            );
    }
}
