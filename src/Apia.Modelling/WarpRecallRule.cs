using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Modelling;

/// <summary>Rule that warns of a warp that uses its recall.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class WarpRecallRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA7003_WarpRecall",
        "A warp leaves its recall unused",
        "'{0}' reads through its recall '{1}', so it may load entities into the app. Read by a statement within the scopes, as "
        + "'(terms, _, scopes) =>' does. Where the warp needs its recall, suppress this warning and say why.",
        "Modelling",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/Meerownymous/Apia#make-the-query-fast-with-a-warp"
    );

    private readonly ImmutableArray<string> warpNames =
        ImmutableArray.Create("Apia.Query.IAggregateWarp`2", "Apia.Query.IProjectionWarp`2");

    private readonly ImmutableArray<string> recallNames = ImmutableArray.Create("Apia.Memory.IRecall");

    private readonly ImmutableArray<string> scopesNames = ImmutableArray.Create("Apia.Memory.Scope.IScopes");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(
            started =>
            {
                var warps = DeclaredInterfaces(
                    started.Compilation,
                    warpNames
                );
                var recalls = DeclaredInterfaces(
                    started.Compilation,
                    recallNames
                );
                var scopes = DeclaredInterfaces(
                    started.Compilation,
                    scopesNames
                );
                started.RegisterOperationBlockAction(block => ReportUsedRecalls(block, warps, recalls, scopes));
            }
        );
    }

    private void ReportUsedRecalls(
        OperationBlockAnalysisContext context,
        ImmutableHashSet<ISymbol> warps,
        ImmutableHashSet<ISymbol> recalls,
        ImmutableHashSet<ISymbol> scopes
    )
    {
        if (BelongsToWarp(context.OwningSymbol, warps))
            foreach (var recall in UsedRecalls(context.OperationBlocks, recalls, scopes))
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        descriptor,
                        recall.Locations[0],
                        context.OwningSymbol.ContainingType.Name,
                        recall.Name
                    )
                );
    }

    private static ImmutableHashSet<ISymbol> DeclaredInterfaces(Compilation compilation, ImmutableArray<string> names) =>
        names.SelectMany(name => compilation.GetTypesByMetadataName(name))
            .ToImmutableHashSet<ISymbol>(SymbolEqualityComparer.Default);

    private static bool BelongsToWarp(ISymbol owner, ImmutableHashSet<ISymbol> warps) =>
        owner is { ContainingType: { } declared } && declared.AllInterfaces.Any(worn => warps.Contains(worn.OriginalDefinition));

    private static IEnumerable<ISymbol> UsedRecalls(
        ImmutableArray<IOperation> operations,
        ImmutableHashSet<ISymbol> recalls,
        ImmutableHashSet<ISymbol> scopes
    ) =>
        operations.SelectMany(operation => operation.DescendantsAndSelf())
            .OfType<IParameterReferenceOperation>()
            .Where(reference => !IsHandedOn(reference))
            .Select(reference => reference.Parameter)
            .Where(parameter => recalls.Contains(parameter.Type) && TakesScopes(parameter.ContainingSymbol, scopes))
            .Distinct<ISymbol>(SymbolEqualityComparer.Default);

    private static bool IsHandedOn(IParameterReferenceOperation reference) =>
        reference.Parameter.ContainingType.IsAbstract
            && reference.Parent is IArgumentOperation { Parent: IInvocationOperation { TargetMethod.MethodKind: MethodKind.DelegateInvoke } };

    private static bool TakesScopes(ISymbol function, ImmutableHashSet<ISymbol> scopes) =>
        function is IMethodSymbol { Parameters: var parameters } && parameters.Any(parameter => scopes.Contains(parameter.Type));
}
