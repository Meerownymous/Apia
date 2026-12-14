using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Queries;

/// <summary>
/// Fails the build where a warp is made for anything but the terms of a query of its own result, or a query of its
/// own result that asks with no values.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class WarpTermsRule : DiagnosticAnalyzer
{
    private const string TERMS_NAME = "Terms";

    private readonly DiagnosticDescriptor descriptor = new(
        "APIA6002",
        "A warp is made for the terms of its query",
        "'{0}' is made for '{1}', {2}. A warp is made for the record named Terms nested in a query of its own result, or for a query of its own result that hands no terms.",
        "Queries",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    // Each warp interface with the query interface its terms belong to.
    private readonly ImmutableDictionary<string, string> queriesByWarp = ImmutableDictionary<string, string>.Empty
        .Add("Apia.Query.IAggregateWarp`2", "Apia.Query.IAggregateQuery`1")
        .Add("Apia.Query.IProjectionWarp`2", "Apia.Query.IProjectionQuery`1");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private void Analyze(SymbolAnalysisContext context)
    {
        var warp = (INamedTypeSymbol)context.Symbol;
        if (warp.TypeKind != TypeKind.Class)
            return;
        foreach (var warped in warp.AllInterfaces)
        {
            if (queriesByWarp.TryGetValue(warped.QualifiedName(), out var asked) &&
                warped.TypeArguments[0].TypeKind != TypeKind.TypeParameter &&
                Flaw(warped.TypeArguments[0], warped.TypeArguments[1], asked) is { } flaw
            )
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        descriptor,
                        warp.Locations[0],
                        warp.Name,
                        warped.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                        flaw
                    )
                );
        }
    }

    /// <summary>What is wrong with a warp of the given result made for the terms, or nothing where they fit.</summary>
    private static string? Flaw(ITypeSymbol terms, ITypeSymbol result, string asked) =>
        terms.IsRecord && terms.Name == TERMS_NAME && terms.ContainingType is { } holder
            ? ResultFlaw(holder, result, asked, "whose query")
            : Answered(terms, asked) is not null
                ? HeldTermsFlaw(terms) ?? ResultFlaw(terms, result, asked, "which")
                : "which is neither the terms of a query nor a query";

    /// <summary>What is wrong with the result the query answers, or nothing where it is the warp's.</summary>
    private static string? ResultFlaw(ITypeSymbol query, ITypeSymbol result, string asked, string subject) =>
        Answered(query, asked) is { } answered
            ? SymbolEqualityComparer.Default.Equals(answered, result)
                ? null
                : $"{subject} answers '{answered.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}'"
            : $"{subject} is no query of this kind";

    /// <summary>A flaw where the query declares terms of its own, which a warp of it is made for.</summary>
    private static string? HeldTermsFlaw(ITypeSymbol query) =>
        query.GetTypeMembers(TERMS_NAME)
            .Any()
            ? $"a query that hands its terms; make it for '{query.Name}.{TERMS_NAME}'"
            : null;

    /// <summary>The result the given query interface answers on the type, or nothing where it does not wear it.</summary>
    private static ITypeSymbol? Answered(ITypeSymbol query, string asked) =>
        query.AllInterfaces
            .Where(worn => worn.QualifiedName() == asked)
            .Select(worn => worn.TypeArguments[0])
            .FirstOrDefault();
}
