using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Rules.Queries;

/// <summary>
/// Fails the build where a query is made of other terms than its own nested Terms, or a class makes no query of its
/// Terms.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TermsRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor foreignTerms = new(
        "APIA6001",
        "A query hands its own terms",
        "'{0}' is handed '{1}' as its terms. A query hands its values as a record named Terms, nested in the query "
        + "itself: declare 'public sealed record Terms(...)' in '{0}'.",
        "Queries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private readonly DiagnosticDescriptor unhandedTerms = new(
        "APIA6003",
        "A query hands the terms it declares",
        "'{0}' declares Terms and is made of no query of them, so no warp made for them ever answers. Make '{0}' of "
        + "a TermedAggregateQuery or TermedProjectionQuery of its Terms.",
        "Queries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private readonly ImmutableHashSet<string> termedQueryNames = ImmutableHashSet.Create(
        "Apia.Query.TermedAggregateQuery`2",
        "Apia.Query.TermedProjectionQuery`2"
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
                    symbol => Analyze(symbol, termedQueries),
                    SymbolKind.NamedType
                );
            }
        );
    }

    /// <summary>
    /// Reports the terms each termed query of the class is made of, and its own terms where none is made of them.
    /// </summary>
    private void Analyze(SymbolStartAnalysisContext context, ImmutableHashSet<ISymbol> termedQueries)
    {
        var declared = (INamedTypeSymbol)context.Symbol;
        var handed = 0;
        context.RegisterOperationAction(
            operation =>
            {
                foreach (var terms in TermsOfMade(operation.Operation, termedQueries))
                    if (
                        new IsNestedTerms(terms)
                            .Holds()
                        && SymbolEqualityComparer.Default.Equals(terms.ContainingType, declared)
                    )
                        System.Threading.Interlocked.Increment(ref handed);
                    else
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

    /// <summary>The terms of the termed query the operation makes, or nothing where it makes another object.</summary>
    private static IEnumerable<ITypeSymbol> TermsOfMade(
        IOperation operation,
        ImmutableHashSet<ISymbol> termedQueries
    ) =>
        ((IObjectCreationOperation)operation).Type is INamedTypeSymbol made &&
        termedQueries.Contains(made.OriginalDefinition)
            ? [made.TypeArguments[0]]
            : [];
}
