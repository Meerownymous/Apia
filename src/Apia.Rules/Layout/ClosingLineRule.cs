using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Layout;

/// <summary>Reports a "." that begins a line directly below a closing line.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClosingLineRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA2006",
        "A call follows the closing line before it",
        "This '.' follows closing signs that begin their line. Put it behind the '{0}' there.",
        "Layout",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(Analyze);
    }

    private void Analyze(SyntaxTreeAnalysisContext context)
    {
        foreach (var dot in context.Tree.GetRoot(context.CancellationToken)
            .DescendantTokens()
            .Where(IsDropped)
        )
            context.ReportDiagnostic(
                Diagnostic.Create(
                    descriptor,
                    dot.GetLocation(),
                    dot.GetPreviousToken().Text
                )
            );
    }

    /// <summary>Whether the token is a "." on the line under a closing line.</summary>
    private static bool IsDropped(SyntaxToken token) =>
        token.IsKind(SyntaxKind.DotToken) &&
        token.FollowsClosingLine() &&
        token.GetLocation().GetLineSpan().StartLinePosition.Line ==
        token.GetPreviousToken().GetLocation().GetLineSpan().StartLinePosition.Line + 1;
}
