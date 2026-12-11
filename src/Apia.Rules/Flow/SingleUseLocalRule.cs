using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Flow;

/// <summary>
/// Warns of a local that a declaration statement gives a value and that could be written where it is read: read in
/// one place, in the statement that follows or behind further declarations that await nothing, evaluated there once
/// and in the same order. A constant, a using declaration, an out variable, the variable of a loop, a local read in a
/// lambda, a loop, a try, a lock or a nested block, a value that the declared type converts, and an awaited value read in an expression that awaits already pass.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SingleUseLocalRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA3002",
        "A local that is read once is written where it is read",
        "'{0}' is declared only to be read once. Write the expression where it is read.",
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
            foreach (var declarator in statement.Declaration.Variables.Where(variable => Inlinable(context, statement, variable)))
                context.ReportDiagnostic(
                    Diagnostic.Create(descriptor, declarator.GetLocation(), declarator.Identifier.ValueText)
                );
    }

    /// <summary>Whether the variable is given a value and read once, where its value could stand in its place.</summary>
    private static bool Inlinable(SyntaxNodeAnalysisContext context, LocalDeclarationStatementSyntax statement, VariableDeclaratorSyntax variable) =>
        variable.Initializer is { } initializer &&
        Keeping(context, initializer) &&
        Uses(context, statement, variable) is { Count: 1 } uses &&
        Readable(statement, initializer, uses[0]);

    /// <summary>Whether the value could stand at the use, evaluated there once and in the same order.</summary>
    private static bool Readable(LocalDeclarationStatementSyntax statement, EqualsValueClauseSyntax initializer, IdentifierNameSyntax use) =>
        Following(statement, use) is { Count: > 0 } passing &&
        passing.Take(passing.Count - 1)
            .All(AwaitlessDeclaration) &&
        !Written(use) &&
        !use.Ancestors()
            .TakeWhile(node => node != statement.Parent)
            .Any(node => Repeating(node, use) || node is BlockSyntax or TryStatementSyntax or LockStatementSyntax) &&
        !(Awaits(initializer) && Awaits(passing[passing.Count - 1]));

    /// <summary>Whether the value keeps its own type in the variable, which a declared type would otherwise convert it to.</summary>
    private static bool Keeping(SyntaxNodeAnalysisContext context, EqualsValueClauseSyntax initializer) =>
        context.SemanticModel.GetTypeInfo(initializer.Value) is { Type: { } own } typing &&
        SymbolEqualityComparer.Default.Equals(own, typing.ConvertedType);

    /// <summary>The places in the enclosing block that name the variable.</summary>
    private static IReadOnlyList<IdentifierNameSyntax> Uses(SyntaxNodeAnalysisContext context, LocalDeclarationStatementSyntax statement, VariableDeclaratorSyntax variable) =>
        statement.Parent!.DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Where(name =>
                name.Identifier.ValueText == variable.Identifier.ValueText &&
                SymbolEqualityComparer.Default.Equals(
                    context.SemanticModel.GetSymbolInfo(name)
                        .Symbol,
                    context.SemanticModel.GetDeclaredSymbol(variable)
                )
            )
            .ToList();

    /// <summary>The statements behind the declaration up to the one that holds the use, that one last.</summary>
    private static IReadOnlyList<StatementSyntax> Following(LocalDeclarationStatementSyntax statement, SyntaxNode use) =>
        statement.Parent!.ChildNodes()
            .OfType<StatementSyntax>()
            .SkipWhile(sibling => sibling != statement)
            .Skip(1)
            .TakeWhile(sibling => sibling.SpanStart <= use.SpanStart)
            .ToList();

    /// <summary>Whether the name is assigned, counted up or down, or handed over by reference.</summary>
    private static bool Written(IdentifierNameSyntax use) =>
        use.Parent is AssignmentExpressionSyntax assignment && assignment.Left == use ||
        use.Parent is PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax ||
        use.Parent is ArgumentSyntax argument && !argument.RefKindKeyword.IsKind(SyntaxKind.None);

    /// <summary>Whether the node runs what it holds at the use more than once, or later.</summary>
    private static bool Repeating(SyntaxNode node, SyntaxNode use) =>
        node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or WhileStatementSyntax or
            DoStatementSyntax or ForStatementSyntax or QueryExpressionSyntax ||
        node is CommonForEachStatementSyntax loop && !loop.Expression.Span.Contains(use.Span);

    /// <summary>Whether the statement is a declaration of locals that awaits nothing.</summary>
    private static bool AwaitlessDeclaration(StatementSyntax statement) =>
        statement is LocalDeclarationStatementSyntax declaration &&
        declaration.UsingKeyword.IsKind(SyntaxKind.None) &&
        !Awaits(declaration);

    /// <summary>Whether the node awaits anywhere in it.</summary>
    private static bool Awaits(SyntaxNode node) =>
        node.DescendantNodesAndSelf()
            .Any(descendant => descendant is AwaitExpressionSyntax);
}
