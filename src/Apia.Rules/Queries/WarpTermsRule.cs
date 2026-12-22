using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Queries;

/// <summary>
/// Fails the build where a warp is made for anything but the Terms of a query of its own kind and result.
/// </summary>
/// <remarks>
/// A warp that leaves its terms open fails as well; only the abstract envelopes may.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class WarpTermsRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA6002",
        "A warp is made for the terms of its query",
        "'{0}' is made for '{1}', {2}. A warp is made for the record named Terms nested in a query of its own result.",
        "Queries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    // Each warp interface with the name of the query interface its terms belong to, both as metadata spells them.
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
                    symbol => Analyze(symbol, queryInterfacesByWarp),
                    SymbolKind.NamedType
                );
            }
        );
    }

    /// <summary>Reports each warp interface the class wears that is made for terms other than its query's.</summary>
    private void Analyze(
        SymbolAnalysisContext context,
        ImmutableDictionary<INamedTypeSymbol, ImmutableHashSet<INamedTypeSymbol>> queryInterfacesByWarp
    )
    {
        var warp = (INamedTypeSymbol)context.Symbol;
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

    /// <summary>What is wrong with a warp of the given result made for the terms, or nothing where they fit.</summary>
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
                    : "which is no record named Terms nested in a query";

    /// <summary>What is wrong with the result the query answers, or nothing where it is the warp's.</summary>
    private static string ResultFlaw(
        ITypeSymbol query,
        ITypeSymbol result,
        ImmutableHashSet<INamedTypeSymbol> queryInterfaces
    ) =>
        AnsweredResult(query, queryInterfaces) is { } answered
            ? SymbolEqualityComparer.Default.Equals(answered, result)
                ? string.Empty
                : $"whose query answers '{answered.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}'"
            : "whose type is no query of this kind";

    /// <summary>
    /// The result of the given query interface on the query, or nothing where the query lacks that interface.
    /// </summary>
    private static ITypeSymbol? AnsweredResult(
        ITypeSymbol query,
        ImmutableHashSet<INamedTypeSymbol> queryInterfaces
    ) =>
        query.AllInterfaces
            .Where(worn => queryInterfaces.Contains(worn.OriginalDefinition))
            .Select(worn => worn.TypeArguments[0])
            .FirstOrDefault();
}
