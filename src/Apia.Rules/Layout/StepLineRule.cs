using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Layout;

/// <summary>Reports a step that shares its line with another one.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StepLineRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA2005",
        "A line holds one step",
        "A step shares this line with another one. Begin a new line with '{0}'.",
        "Layout",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(Analyze);
    }

    private static void Analyze(SyntaxTreeAnalysisContext context)
    {
        foreach (var token in new CrowdedTokens(
            context.Tree.GetRoot(context.CancellationToken)
        ))
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, token.GetLocation(), token.Text)
            );
    }
}
