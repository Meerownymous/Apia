using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>
/// Reports the null literal, in an assignment, an argument, a return and a comparison alike. The border of a
/// third-party API that needs null is marked by a pragma around the one statement that touches it.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NullLiteralRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1016",
        "No null",
        "'null' has no place in the code. Answer with an outcome, a OneOf, and let a value become one by implicit conversion. Where a third-party API needs null, wrap that one statement in '#pragma warning disable APIA1016' and '#pragma warning restore APIA1016', and name the API in a comment above; replace the null there at once.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.NullLiteralExpression);
    }

    private void Analyze(SyntaxNodeAnalysisContext context) =>
        context.ReportDiagnostic(
            Diagnostic.Create(descriptor, context.Node.GetLocation())
        );
}
