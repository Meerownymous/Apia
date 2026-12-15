using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>Reports a doc comment of several sentences, of over twenty-five words or with "the given" twice.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OneSentenceCommentRule : DiagnosticAnalyzer
{
    private const int MAX_WORDS = 25;

    private readonly DiagnosticDescriptor descriptor = new(
        "APIA4008",
        "A doc comment is one short sentence",
        "The doc comment {0}. Say what the object is in one sentence of twenty-five words at most, with \"the given\" once at most (docs/writing.md).",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private readonly Regex block = new(@"<(summary|remarks)>(.*?)</\1>", RegexOptions.Singleline);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(Analyze);
    }

    private void Analyze(SyntaxTreeAnalysisContext context)
    {
        foreach (var comment in
            context.Tree.GetRoot(context.CancellationToken)
                .DescendantTrivia()
                .Where(trivia => trivia.HasStructure && trivia.ToFullString().Contains("///"))
        )
            foreach (var fault in
                block.Matches(comment.ToFullString())
                    .Cast<Match>()
                    .Select(match => Fault(Prose(match.Groups[2].Value)))
                    .Where(fault => fault.Length > 0)
            )
                context.ReportDiagnostic(
                    Diagnostic.Create(descriptor, comment.GetLocation(), fault)
                );
    }

    /// <summary>The words of a comment block, a code element and a reference as one word each.</summary>
    private static string Prose(string block) =>
        Regex.Replace(
            Regex.Replace(
                Regex.Replace(block, @"^\s*///", " ", RegexOptions.Multiline),
                @"<c>.*?</c>|<see[^>]*/>|<[^>]+>",
                " code ",
                RegexOptions.Singleline
            ),
            @"\s+",
            " "
        ).Trim();

    /// <summary>What the prose breaks, or nothing where it holds.</summary>
    private static string Fault(string prose) =>
        Regex.IsMatch(prose, @"[.!?] +\p{Lu}")
            ? "has several sentences"
            : Regex.Matches(prose, @"[\w'’-]+").Count > MAX_WORDS
                ? $"has {Regex.Matches(prose, @"[\w'’-]+").Count} words"
                : Regex.Matches(prose, @"\bthe given\b", RegexOptions.IgnoreCase).Count > 1
                    ? "says \"the given\" more than once"
                    : string.Empty;
}
