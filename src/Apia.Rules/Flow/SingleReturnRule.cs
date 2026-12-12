using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Flow;

/// <summary>
/// Warns of each return statement a method, accessor, local function or lambda holds beyond its first, a yield return
/// counted as one.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SingleReturnRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA3001",
        "A method holds one return statement",
        "A method holds one return statement. Choose the value in one expression: a conditional, a switch expression or a Match.",
        "Flow",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.ReturnStatement, SyntaxKind.YieldReturnStatement);
    }

    private void Analyze(SyntaxNodeAnalysisContext context)
    {
        if (!IsFirstOfItsFunction(context.Node))
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, context.Node.GetLocation())
            );
    }

    private static bool IsFirstOfItsFunction(SyntaxNode statement) =>
        statement == FirstReturn(
            statement.Ancestors()
                .First(node => IsFunction(node) || node is CompilationUnitSyntax)
        );

    private static SyntaxNode FirstReturn(SyntaxNode function) =>
        function.DescendantNodes(node => node == function || !IsFunction(node))
            .First(IsReturn);

    private static bool IsReturn(SyntaxNode node) =>
        node.IsKind(SyntaxKind.ReturnStatement) || node.IsKind(SyntaxKind.YieldReturnStatement);

    private static bool IsFunction(SyntaxNode node) =>
        node is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax or
            AnonymousFunctionExpressionSyntax;
}
