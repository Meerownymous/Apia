using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Queries;

/// <summary>Rule that a warp is made for the Terms of a query with the same kind and result.</summary>
/// <remarks>A warp that leaves its terms open breaks the rule too, unless it is abstract.</remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class WarpTermsRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA6002",
        "A warp is made for the terms of its query",
        "'{0}' is made for '{1}', {2}. A warp is made for the record named Terms nested in a query of its own result, "
        + "or for the NoTerms of a query without values.",
        "Queries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    // Each warp interface, with the query interface that its terms belong to. Both have the names that they have in
    // metadata.
    private readonly ImmutableDictionary<string, string> queryNameByWarp =
        ImmutableDictionary<string, string>.Empty
            .Add("Apia.Query.IAggregateWarp`2", "Apia.Query.IAggregateQuery`1")
            .Add("Apia.Query.IProjectionWarp`2", "Apia.Query.IProjectionQuery`1");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(
            started =>
            {
                var queryInterfacesByWarp = ImmutableDictionary
                    .Create<INamedTypeSymbol, ImmutableHashSet<INamedTypeSymbol>>(SymbolEqualityComparer.Default)
                    .AddRange(
                        queryNameByWarp.SelectMany(names =>
                            started.Compilation
                                .GetTypesByMetadataName(names.Key)
                                .Select(warp =>
                                    new KeyValuePair<INamedTypeSymbol, ImmutableHashSet<INamedTypeSymbol>>(
                                        warp,
                                        started.Compilation
                                            .GetTypesByMetadataName(names.Value)
                                            .ToImmutableHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default)
                                    )
                                )
                        )
                    );
                started.RegisterSymbolAction(
                    // Roslyn hands over each symbol as its base interface.
#pragma warning disable STRICT1021
                    symbol => Analyze(symbol, (INamedTypeSymbol)symbol.Symbol, queryInterfacesByWarp),
#pragma warning restore STRICT1021
                    SymbolKind.NamedType
                );
            }
        );
    }

    /// <summary>Reports each warp interface of the class whose terms do not fit.</summary>
    private void Analyze(
        SymbolAnalysisContext context,
        INamedTypeSymbol warp,
        ImmutableDictionary<INamedTypeSymbol, ImmutableHashSet<INamedTypeSymbol>> queryInterfacesByWarp
    )
    {
        foreach (var worn in warp.AllInterfaces.Where(_ => warp.TypeKind != TypeKind.Interface))
            if (
                queryInterfacesByWarp.TryGetValue(worn.OriginalDefinition, out var queryInterfaces) &&
                !(warp.IsAbstract && worn.TypeArguments[0].TypeKind == TypeKind.TypeParameter) &&
                Flaw(worn.TypeArguments[0], worn.TypeArguments[1], queryInterfaces) is { Length: > 0 } flaw
            )
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        descriptor,
                        warp.Locations[0],
                        warp.Name,
                        worn.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                        flaw
                    )
                );
    }

    /// <summary>What is wrong with the terms for a warp of this result, or an empty text.</summary>
    private static string Flaw(
        ITypeSymbol terms,
        ITypeSymbol result,
        ImmutableHashSet<INamedTypeSymbol> queryInterfaces
    ) =>
        terms.TypeKind == TypeKind.TypeParameter
            ? "which is a type parameter the warp leaves open"
            : new IsNestedTerms(terms)
                .Holds()
                    ? ResultFlaw(terms.ContainingType, result, queryInterfaces)
                    : NoTermsFlaw(terms, result, queryInterfaces);

    /// <summary>What is wrong with the terms where a query without values has to be named, or an empty text.</summary>
    private static string NoTermsFlaw(
        ITypeSymbol terms,
        ITypeSymbol result,
        ImmutableHashSet<INamedTypeSymbol> queryInterfaces
    ) =>
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        terms is INamedTypeSymbol { TypeArguments: { Length: 1 } queries } &&
#pragma warning restore STRICT1022
        new IsNoTerms(terms)
            .Holds()
                ? OwnTermsFlaw(queries[0], result, queryInterfaces)
                : "which is no record named Terms nested in a query";

    /// <summary>What is wrong with the named query, or an empty text.</summary>
    private static string OwnTermsFlaw(
        ITypeSymbol query,
        ITypeSymbol result,
        ImmutableHashSet<INamedTypeSymbol> queryInterfaces
    ) =>
        query.GetTypeMembers("Terms")
            .Any(nested =>
                new IsNestedTerms(nested)
                    .Holds()
            )
                ? "whose query has terms of its own"
                : ResultFlaw(query, result, queryInterfaces);

    /// <summary>What is wrong with the query's result, or an empty text if it is the warp's.</summary>
    private static string ResultFlaw(
        ITypeSymbol query,
        ITypeSymbol result,
        ImmutableHashSet<INamedTypeSymbol> queryInterfaces
    ) =>
        query.AllInterfaces
            .Where(worn => queryInterfaces.Contains(worn.OriginalDefinition))
            .Select(worn => worn.TypeArguments[0])
            .Select(answered =>
                SymbolEqualityComparer.Default.Equals(answered, result)
                    ? string.Empty
                    : $"whose query answers '{answered.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}'"
            ).DefaultIfEmpty("whose type is no query of this kind")
            .First();
}
