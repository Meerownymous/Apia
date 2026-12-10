using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>
/// Reports a class that carries the bare name of its interface, or leaves out the noun of that interface, in its
/// number. Interfaces of System and Xunit pass, and so do those whose classes are named for a fact or a deed.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class InterfaceNounRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA4001",
        "A class carries a word of its own and the noun of its interface",
        "'{0}' implements {1}. Its name says what is special about it and carries the word {2}, spelled like this: singular where the interface is singular, plural where it is plural.",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    // A condition is named for the fact it states, a use case for what it does.
    private static readonly ImmutableHashSet<string> NAMED_OTHERWISE = ImmutableHashSet.Create("ICondition", "IUseCase");

    // Collections, resources and test data are whatever they hold.
    private static readonly ImmutableHashSet<string> GENERAL_NAMESPACES = ImmutableHashSet.Create("System", "Xunit");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind != TypeKind.Class)
            return;
        foreach (var contract in
            OutermostInterfaces(type)
                .Where(contract => HasNoun(contract) && !IsNamedAfter(type, contract))
        )
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, type.Locations[0], type.Name, contract.Name, Noun(contract))
            );
    }

    /// <summary>The interfaces of the type, less those that another one of them is built on.</summary>
    private static IEnumerable<INamedTypeSymbol> OutermostInterfaces(INamedTypeSymbol type) =>
        type.AllInterfaces.Except(
            type.AllInterfaces.SelectMany(contract => contract.AllInterfaces),
            SymbolEqualityComparer.Default
        )
            .Cast<INamedTypeSymbol>();

    /// <summary>Whether the classes of the interface carry its noun: one ending in -able names a trait.</summary>
    private static bool HasNoun(INamedTypeSymbol contract) =>
        !GENERAL_NAMESPACES.Contains(
            contract.ContainingNamespace.ToDisplayString()
                .Split('.')[0]
        )
        && !NAMED_OTHERWISE.Contains(contract.Name)
        && !contract.Name.EndsWith("able");

    /// <summary>Whether the type's name holds the noun of the interface, and a word beside the interface's name.</summary>
    private static bool IsNamedAfter(INamedTypeSymbol type, INamedTypeSymbol contract) =>
        $"I{type.Name}" != contract.Name
        && Words(type.Name)
            .Contains(Noun(contract));

    /// <summary>The last word of the interface's name.</summary>
    private static string Noun(INamedTypeSymbol contract) =>
        Words(contract.Name)
            .Last();

    private static IEnumerable<string> Words(string name) =>
        Regex.Matches(name, "[A-Z][a-z0-9]*")
            .Cast<Match>()
            .Select(word => word.Value);
}
