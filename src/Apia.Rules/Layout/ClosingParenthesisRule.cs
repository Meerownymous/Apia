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
    private static readonly DiagnosticDescriptor descriptor = new(
        "APIA2001",
        "A closing parenthesis stands level with its opening line",
        "This ')' closes a pair opened on line {0}. Begin a line with it, at the indentation of line {0}.",
        "Layout",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(Analyze);
    }

    private static void Analyze(SyntaxTreeAnalysisContext context)
    {
        var text = context.Tree.GetText(context.CancellationToken);
        foreach (var closingSign in context.Tree.GetRoot(context.CancellationToken)
            .DescendantTokens()
            .Where(IsClosing)
        )
        foreach (var openingSign in closingSign.Parent!.ChildTokens()
            .Where(token => token.IsKind(SyntaxKind.OpenParenToken))
        )
            if (!IsLevel(text, openingSign, closingSign))
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        descriptor,
                        closingSign.GetLocation(),
                        text.Lines.GetLineFromPosition(openingSign.SpanStart).LineNumber + 1
                    )
                );
    }

    private static bool IsClosing(SyntaxToken token) =>
        token.IsKind(SyntaxKind.CloseParenToken) && !token.IsMissing;

    /// <summary>Whether the pair stands on one line, or its ")" begins a line indented as the line of its "(".</summary>
    private static bool IsLevel(SourceText text, SyntaxToken openingSign, SyntaxToken closingSign) =>
        SharesLine(
            text.Lines.GetLineFromPosition(openingSign.SpanStart),
            text.Lines.GetLineFromPosition(closingSign.SpanStart)
        ) ||
        BeginsItsLine(text, closingSign) &&
        Indentation(
            text.Lines.GetLineFromPosition(openingSign.SpanStart)
        ) ==
        Indentation(
            text.Lines.GetLineFromPosition(closingSign.SpanStart)
        );

    private static bool SharesLine(TextLine openingLine, TextLine closingLine) =>
        openingLine.LineNumber == closingLine.LineNumber;

    /// <summary>Whether nothing but closing signs stands before the token on its line.</summary>
    private static bool BeginsItsLine(SourceText text, SyntaxToken closingSign) =>
        text.ToString(
            TextSpan.FromBounds(
                text.Lines.GetLineFromPosition(closingSign.SpanStart).Start,
                closingSign.SpanStart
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
