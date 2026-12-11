using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Flow;

/// <summary>
/// Warns of a local that a declaration statement gives a value and that is read in exactly one place; a constant, a
/// using declaration, an out variable and the variable of a loop pass.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SingleUseLocalRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA3002",
        "A local is used in more than one place",
        "'{0}' is declared and used in one place. Write the expression where it stands; a local stays where it names a step of the flow, or is used twice.",
        "Flow",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.LocalDeclarationStatement);
    }

    private void Analyze(SyntaxNodeAnalysisContext context)
    {
        var statement = (LocalDeclarationStatementSyntax)context.Node;
        if (!statement.IsConst && statement.UsingKeyword.IsKind(SyntaxKind.None))
            foreach (var declarator in statement.Declaration.Variables.Where(variable => Uses(context, statement, variable) == 1))
                context.ReportDiagnostic(
                    Diagnostic.Create(descriptor, declarator.GetLocation(), declarator.Identifier.ValueText)
                );
    }

    /// <summary>The number of places in the enclosing block that name the variable.</summary>
    private static int Uses(SyntaxNodeAnalysisContext context, LocalDeclarationStatementSyntax statement, VariableDeclaratorSyntax variable) =>
        statement.Parent!.DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Count(name =>
                name.Identifier.ValueText == variable.Identifier.ValueText &&
                SymbolEqualityComparer.Default.Equals(
                    context.SemanticModel.GetSymbolInfo(name)
                        .Symbol,
                    context.SemanticModel.GetDeclaredSymbol(variable)
                )
            );
}
