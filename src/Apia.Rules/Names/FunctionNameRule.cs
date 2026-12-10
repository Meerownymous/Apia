using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Names;

/// <summary>
/// Reports a function that makes one thing of another and whose name leaves out either, one that states a fact let
/// pass.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FunctionNameRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA4005",
        "A function is named for what it makes of what",
        "'{0}' makes one thing of another. Name both, such as 'identitiesAsMemory' for a Func<IIdentities, IMemory>.",
        "Names",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    private static readonly Regex NAMES_BOTH = new("[a-z0-9]As[A-Z]");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Parameter, SymbolKind.Field);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        if (!context.Symbol.IsImplicitlyDeclared
            && !NAMES_BOTH.IsMatch(context.Symbol.Name)
            && MakesOneOfAnother(Declared(context.Symbol))
        )
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, context.Symbol.Locations[0], context.Symbol.Name)
            );
    }

    /// <summary>What the parameter or the field is declared as.</summary>
    private static ITypeSymbol? Declared(ISymbol symbol) =>
        symbol switch
        {
            IParameterSymbol parameter => parameter.Type,
            IFieldSymbol field => field.Type,
            _ => null
        };

    /// <summary>
    /// Whether it is a function of one thing to another; one that answers a fact, acts, or answers what its caller
    /// picks is none.
    /// </summary>
    private static bool MakesOneOfAnother(ITypeSymbol? declared) =>
        declared is INamedTypeSymbol { Name: "Func", Arity: 2 } function
        && function.ContainingNamespace.ToDisplayString() == "System"
        && function.TypeArguments[1] is { SpecialType: not SpecialType.System_Boolean } made
        && made is not ITypeParameterSymbol
        && made.ToDisplayString() != "System.Threading.Tasks.Task";
}
