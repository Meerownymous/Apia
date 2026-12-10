using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>Reports a doc comment that speaks of a type, the media type of raw data let pass.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PlainCommentRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA4003",
        "A doc comment speaks of the thing itself",
        "The doc comment speaks of a type. Name the thing itself: \"The store of one entity\" says what \"The store of entities of type T\" spells out of the signature.",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private static readonly Regex TYPE_WORD = new(@"(?<!\bmedia )\btypes?\b", RegexOptions.IgnoreCase);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(Analyze);
    }

    private static void Analyze(SyntaxTreeAnalysisContext context)
    {
        foreach (var comment in
            context.Tree.GetRoot(context.CancellationToken)
                .DescendantTrivia()
                .Where(IsDocComment)
        )
            if (TYPE_WORD.IsMatch(comment.ToFullString()))
                context.ReportDiagnostic(
                    Diagnostic.Create(DESCRIPTOR, comment.GetLocation())
                );
    }

    /// <summary>Whether the trivia is a doc comment, which is an ordinary one where the build writes no documentation.</summary>
    private static bool IsDocComment(SyntaxTrivia trivia) =>
        trivia.ToFullString()
            .TrimStart()
            .StartsWith("///", StringComparison.Ordinal)
        || trivia.HasStructure && trivia.ToFullString().Contains("///");
}
