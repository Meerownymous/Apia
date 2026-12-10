using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Apia.Rules.Layout;

/// <summary>
/// Reports a ")" closing a pair that spans lines, unless it begins its line, behind at most other closing signs, at the
/// indentation of the line holding its "(".
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClosingParenthesisRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA2001",
        "A closing parenthesis stands level with its opening line",
        "This ')' closes a pair opened on line {0}. Begin a line with it, at the indentation of line {0}.",
        "Layout",
        DiagnosticSeverity.Error,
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
        var text = context.Tree.GetText(context.CancellationToken);
        foreach (var close in context.Tree.GetRoot(context.CancellationToken)
            .DescendantTokens()
            .Where(IsClosing)
        )
        foreach (var open in close.Parent!.ChildTokens()
            .Where(token => token.IsKind(SyntaxKind.OpenParenToken))
        )
            if (!IsLevel(text, open, close))
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        DESCRIPTOR,
                        close.GetLocation(),
                        text.Lines.GetLineFromPosition(open.SpanStart).LineNumber + 1
                    )
                );
    }

    private static bool IsClosing(SyntaxToken token) =>
        token.IsKind(SyntaxKind.CloseParenToken) && !token.IsMissing;

    /// <summary>Whether the pair stands on one line, or its ")" begins a line indented as the line of its "(".</summary>
    private static bool IsLevel(SourceText text, SyntaxToken open, SyntaxToken close) =>
        SharesLine(
            text.Lines.GetLineFromPosition(open.SpanStart),
            text.Lines.GetLineFromPosition(close.SpanStart)
        ) ||
        BeginsItsLine(text, close) &&
        Indentation(
            text.Lines.GetLineFromPosition(open.SpanStart)
        ) ==
        Indentation(
            text.Lines.GetLineFromPosition(close.SpanStart)
        );

    private static bool SharesLine(TextLine opening, TextLine closing) =>
        opening.LineNumber == closing.LineNumber;

    /// <summary>Whether nothing but closing signs stands before the token on its line.</summary>
    private static bool BeginsItsLine(SourceText text, SyntaxToken close) =>
        text.ToString(
            TextSpan.FromBounds(
                text.Lines.GetLineFromPosition(close.SpanStart).Start,
                close.SpanStart
            )
        )
            .TrimStart()
            .All(sign => sign is '}' or ']' or ')');

    private static string Indentation(TextLine line) =>
        new(
            line.ToString()
                .TakeWhile(char.IsWhiteSpace)
                .ToArray()
        );
}
