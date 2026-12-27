using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Rules.Queries;

/// <summary>Rule that a query passes on its own nested Terms or names itself, and no other query.</summary>
// A class whose Terms go to no query breaks it too.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TermsRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor foreignTerms = new(
        "APIA6001",
        "A query hands its own terms",
        "'{0}' is handed '{1}' as its terms. A query hands its values as a record named Terms, nested in the query "
        + "itself: declare 'public sealed record Terms(...)' in '{0}'. A query without values names itself, as "
        + "UntermedAggregateQuery<{0}, ...> does.",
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
                    // Roslyn hands over each symbol as its base interface.
#pragma warning disable STRICT1021
                    symbol => Analyze(symbol, (INamedTypeSymbol)symbol.Symbol, termedQueries),
#pragma warning restore STRICT1021
                    SymbolKind.NamedType
                );
            }
        );
    }

    /// <summary>Reports terms of another class, and own Terms passed to no query.</summary>
    private void Analyze(SymbolStartAnalysisContext context, INamedTypeSymbol declared, ImmutableHashSet<ISymbol> termedQueries)
    {
        var handed = 0;
        context.RegisterOperationAction(
            operation =>
            {
                // Roslyn hands over each operation as its base interface.
#pragma warning disable STRICT1021
                foreach (var terms in TermsOfMade((IObjectCreationOperation)operation.Operation, termedQueries))
#pragma warning restore STRICT1021
                    if (
                        new IsNestedTerms(terms)
                            .Holds()
                        && SymbolEqualityComparer.Default.Equals(terms.ContainingType, declared)
                    )
                        System.Threading.Interlocked.Increment(ref handed);
                    else if (!Names(terms, declared))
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

    /// <summary>Whether the terms name the class itself or a parameter that it leaves open.</summary>
    private static bool Names(ITypeSymbol terms, INamedTypeSymbol declared) =>
        SymbolEqualityComparer.Default.Equals(terms, declared) ||
        declared.TypeParameters.Contains(terms, SymbolEqualityComparer.Default) ||
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        terms is INamedTypeSymbol { TypeArguments: { Length: 1 } queries } &&
#pragma warning restore STRICT1022
        new IsNoTerms(terms)
            .Holds() &&
        Names(queries[0], declared);

    /// <summary>Terms or the name of the created query, or nothing if something else is created.</summary>
    private static IEnumerable<ITypeSymbol> TermsOfMade(
        IObjectCreationOperation creation,
        ImmutableHashSet<ISymbol> termedQueries
    ) =>
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        creation.Type is INamedTypeSymbol made &&
#pragma warning restore STRICT1022
        termedQueries.Contains(made.OriginalDefinition)
            ? [made.TypeArguments[0]]
            : [];
}
