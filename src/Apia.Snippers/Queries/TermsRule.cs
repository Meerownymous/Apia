using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Snippers.Queries;

/// <summary>Rule that a query either passes on its own nested Terms or names itself, but never another query.</summary>
// A class that doesn't pass its Terms to a query breaks the rule too.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TermsRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor foreignTerms = new(
        "APIA6001_ForeignTerms",
        "A query hands its own terms",
        "'{0}' is handed '{1}' as its terms. A query hands its values as a record named Terms, nested in the query "
        + "itself: declare 'public sealed record Terms(...)' in '{0}'. A query without values names itself, as "
        + "UntermedAggregateQuery<{0}, ...> does.",
        "Apia.Snippers",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/Meerownymous/Apia/blob/main/docs/rules/APIA6001_ForeignTerms.md"
    );

    private readonly DiagnosticDescriptor unhandedTerms = new(
        "APIA6003_UnhandedTerms",
        "A query hands the terms it declares",
        "'{0}' declares Terms and is made of no query of them, so no warp made for them ever answers. Make '{0}' of "
        + "a TermedAggregateQuery or TermedProjectionQuery of its Terms.",
        "Apia.Snippers",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/Meerownymous/Apia/blob/main/docs/rules/APIA6003_UnhandedTerms.md"
    );

    private readonly ImmutableHashSet<string> termedQueryNames = ImmutableHashSet.Create(
        "Apia.Query.TermedAggregateQuery`2",
        "Apia.Query.TermedProjectionQuery`2",
        "Apia.Query.UntermedAggregateQuery`2",
        "Apia.Query.UntermedProjectionQuery`2"
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(foreignTerms, unhandedTerms);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(
            started =>
            {
                var termedQueries = termedQueryNames
                    .SelectMany(name => started.Compilation.GetTypesByMetadataName(name))
                    .ToImmutableHashSet<ISymbol>(SymbolEqualityComparer.Default);
                started.RegisterSymbolStartAction(
#pragma warning disable SNIP1021_Cast
                    symbol => ReportMisusedTerms(symbol, (INamedTypeSymbol)symbol.Symbol, termedQueries),
#pragma warning restore SNIP1021_Cast
                    SymbolKind.NamedType
                );
            }
        );
    }

    private void ReportMisusedTerms(SymbolStartAnalysisContext context, INamedTypeSymbol declared, ImmutableHashSet<ISymbol> termedQueries)
    {
        var handed = 0;
        context.RegisterOperationAction(
            operation =>
            {
#pragma warning disable SNIP1021_Cast
                foreach (var terms in TermsOfCreatedQuery((IObjectCreationOperation)operation.Operation, termedQueries))
#pragma warning restore SNIP1021_Cast
                    if (
                        new IsNestedTerms(terms)
                            .Holds()
                        && SymbolEqualityComparer.Default.Equals(terms.ContainingType, declared)
                    )
                        System.Threading.Interlocked.Increment(ref handed);
                    else if (!NameClassOrParameter(terms, declared))
                        operation.ReportDiagnostic(
                            Diagnostic.Create(
                                foreignTerms,
                                operation.Operation.Syntax.GetLocation(),
                                declared.Name,
                                terms.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                            )
                        );
            },
            OperationKind.ObjectCreation
        );
        context.RegisterSymbolEndAction(
            ended =>
            {
                if (handed == 0
                    && declared.GetTypeMembers("Terms")
                        .Any(nested =>
                            new IsNestedTerms(nested)
                                .Holds()
                        )
                )
                    ended.ReportDiagnostic(
                        Diagnostic.Create(unhandedTerms, declared.Locations[0], declared.Name)
                    );
            }
        );
    }

    private static bool NameClassOrParameter(ITypeSymbol terms, INamedTypeSymbol declared) =>
        SymbolEqualityComparer.Default.Equals(terms, declared) ||
        declared.TypeParameters.Contains(terms, SymbolEqualityComparer.Default) ||
        terms is INamedTypeSymbol { TypeArguments: { Length: 1 } queries } &&
        new IsNoTerms(terms)
            .Holds() &&
        NameClassOrParameter(queries[0], declared);

    private static IEnumerable<ITypeSymbol> TermsOfCreatedQuery(
        IObjectCreationOperation creation,
        ImmutableHashSet<ISymbol> termedQueries
    ) =>
        creation.Type is INamedTypeSymbol made &&
        termedQueries.Contains(made.OriginalDefinition)
            ? [made.TypeArguments[0]]
            : [];
}
