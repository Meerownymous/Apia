using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Apia.Rules.Layout;

/// <summary>
/// Reports, in a fluent chain that spans lines at a ".", a call behind the first that shares its line with more than
/// closing signs, and a "." that begins a line at another depth than one level under the line the chain starts on.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ChainLineRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA2002",
        "A broken chain takes a line for each further call",
        "This '.' belongs to the chain starting on line {0}. Begin a line with it, one level under line {0}.",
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
        var text = context.Tree.GetText(context.CancellationToken);
        foreach (var end in context.Tree.GetRoot(context.CancellationToken)
            .DescendantNodes()
            .OfType<ExpressionSyntax>()
        )
        {
            var links = new ChainLinks(end)
                .ToList();
            if (links.Any(link => BeginsLine(text, link.Dot)))
                foreach (var link in links.Where(link => IsMisplaced(text, link)))
                    context.ReportDiagnostic(
                        Diagnostic.Create(
                            descriptor,
                            link.Dot.GetLocation(),
                            Line(text, link.Start).LineNumber + 1
                        )
                    );
        }
    }

    private static bool IsMisplaced(SourceText text, (SyntaxToken Dot, SyntaxToken Start, bool IsLaterCall) link) =>
        BeginsLine(text, link.Dot)
            ? Depth(text, link.Dot) != Depth(text, link.Start) + 4
            : link.IsLaterCall && !link.Dot.FollowsClosingLine();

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
