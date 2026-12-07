using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Apia.Rules.Layout;

/// <summary>
/// Reports a "?" or ":" of a conditional spanning lines unless it begins a line one level under the line the conditional
/// starts on, two levels where the condition holds a broken chain.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConditionalLineRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Descriptor = new(
        "APIA2003",
        "A broken conditional begins a line with each of its signs",
        "This '{0}' belongs to the conditional starting on line {1}. Begin a line with it, {2} under line {1}.",
        "Layout",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(Analyze);
    }

    private static void Analyze(SyntaxTreeAnalysisContext context)
    {
        var text = context.Tree.GetText(context.CancellationToken);
        foreach (var conditional in context.Tree.GetRoot(context.CancellationToken)
            .DescendantNodes()
            .OfType<ConditionalExpressionSyntax>()
            .Where(conditional => SpansLines(text, conditional)))
        {
            var start = conditional.GetFirstToken();
            var levels = HoldsBrokenChain(text, conditional.Condition) ? 2 : 1;
            foreach (var sign in new[] { conditional.QuestionToken, conditional.ColonToken })
                if (!BeginsLine(text, sign) || Depth(text, sign) != Depth(text, start) + 4 * levels)
                    context.ReportDiagnostic(
                        Diagnostic.Create(
                            Descriptor,
                            sign.GetLocation(),
                            sign.Text,
                            Line(text, start).LineNumber + 1,
                            levels == 1 ? "one level" : "two levels"
                        )
                    );
        }
    }

    private static bool SpansLines(SourceText text, SyntaxNode node) =>
        Line(text, node.GetFirstToken()).LineNumber != Line(text, node.GetLastToken()).LineNumber;

    private static bool HoldsBrokenChain(SourceText text, ExpressionSyntax condition) =>
        condition.DescendantNodesAndSelf()
            .OfType<ExpressionSyntax>()
            .Any(end =>
                new ChainLinks(end)
                    .Any(link => BeginsLine(text, link.Dot))
            );

    private static bool BeginsLine(SourceText text, SyntaxToken token) =>
        string.IsNullOrWhiteSpace(
            text.ToString(
                TextSpan.FromBounds(
                    Line(text, token).Start,
                    token.SpanStart
                )
            )
        );

    private static int Depth(SourceText text, SyntaxToken token) =>
        Line(text, token)
            .ToString()
            .TakeWhile(char.IsWhiteSpace)
            .Count();

    private static TextLine Line(SourceText text, SyntaxToken token) =>
        text.Lines.GetLineFromPosition(token.SpanStart);
}
