using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Rules.Queries;

/// <summary>
/// Fails the build where a query is made of terms that are not a record named Terms nested in the very class that
/// makes it, so that the terms of one query belong to it alone.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TermsRule : DiagnosticAnalyzer
{
    private const string TERMS_NAME = "Terms";

    private readonly DiagnosticDescriptor descriptor = new(
        "APIA6001",
        "A query hands its own terms",
        "'{0}' is handed '{1}' as its terms. A query hands its values as a record named Terms, nested in the query itself: declare 'public sealed record Terms(...)' in '{0}'.",
        "Queries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private readonly ImmutableHashSet<string> termedQueries = ImmutableHashSet.Create(
        "Apia.Query.TermedAggregateQuery`2",
        "Apia.Query.TermedProjectionQuery`2"
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(Analyze, OperationKind.ObjectCreation);
    }

    private void Analyze(OperationAnalysisContext context)
    {
        if (((IObjectCreationOperation)context.Operation).Type is INamedTypeSymbol made &&
            termedQueries.Contains(made.QualifiedName()) &&
            context.ContainingSymbol.ContainingType is { } query &&
            !IsOwnTerms(made.TypeArguments[0], query)
        )
            context.ReportDiagnostic(
                Diagnostic.Create(
                    descriptor,
                    context.Operation.Syntax.GetLocation(),
                    query.Name,
                    made.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                )
            );
    }

    /// <summary>Whether the terms are a record named Terms that the query declares within itself.</summary>
    private static bool IsOwnTerms(ITypeSymbol terms, INamedTypeSymbol query) =>
        terms.IsRecord && terms.Name == TERMS_NAME &&
        SymbolEqualityComparer.Default.Equals(terms.ContainingType?.OriginalDefinition, query.OriginalDefinition);
}
