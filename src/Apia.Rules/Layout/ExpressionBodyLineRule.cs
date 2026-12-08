using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Apia.Rules.Layout;

/// <summary>
/// Reports an expression body whose "=&gt;" begins a line, whose "await" stands below its "=&gt;", or whose broken chain or
/// conditional begins behind the "=&gt;".
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ExpressionBodyLineRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Descriptor = new(
        "APIA2004",
        "A broken expression body begins below its arrow",
        "{0}",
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
        foreach (var body in context.Tree.GetRoot(context.CancellationToken)
            .DescendantNodes()
            .OfType<ArrowExpressionClauseSyntax>())
            if (BeginsLine(text, body.ArrowToken))
                Report(context, body.ArrowToken, "End the line before with this '=>'.");
            else if (body.Expression is AwaitExpressionSyntax awaited && BeginsLine(text, awaited.AwaitKeyword))
                Report(context, awaited.AwaitKeyword, "Put this 'await' behind its '=>'.");
            else if (IsBroken(text, body.Expression) && !BeginsLine(
                text,
                Operand(body.Expression)
                    .GetFirstToken()
            ))
                Report(
                    context,
                    Operand(body.Expression)
                        .GetFirstToken(),
                    "Begin a line with this expression."
                );
    }

    private static void Report(SyntaxTreeAnalysisContext context, SyntaxToken token, string advice) =>
        context.ReportDiagnostic(
            Diagnostic.Create(Descriptor, token.GetLocation(), advice)
        );

    /// <summary>What the body awaits, or the body itself where it awaits nothing.</summary>
    private static ExpressionSyntax Operand(ExpressionSyntax body) =>
        body is AwaitExpressionSyntax awaited ? awaited.Expression : body;

    private static bool IsBroken(SourceText text, ExpressionSyntax body) =>
        body is ConditionalExpressionSyntax
            ? Line(text, body.GetFirstToken()).LineNumber != Line(text, body.GetLastToken()).LineNumber
            : new ChainLinks(
                Operand(body)
            )
                .Any(link => BeginsLine(text, link.Dot));

    private static bool BeginsLine(SourceText text, SyntaxToken token) =>
        string.IsNullOrWhiteSpace(
            text.ToString(
                TextSpan.FromBounds(
                    Line(text, token).Start,
                    token.SpanStart
                )
            )
        );

    private static TextLine Line(SourceText text, SyntaxToken token) =>
        text.Lines.GetLineFromPosition(token.SpanStart);
}
