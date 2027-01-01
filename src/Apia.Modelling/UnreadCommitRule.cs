using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Modelling;

/// <summary>Rule that warns if you don't read the outcome of a commit.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnreadCommitRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA7002_UnreadCommit",
        "The outcome of a commit is read",
        "This commit may be Stale, and then nothing was written. Answer both outcomes with Match.",
        "Modelling",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/Meerownymous/Apia#let-two-people-write-at-once"
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(ReportUnreadCommits);
    }

    private void ReportUnreadCommits(CompilationStartAnalysisContext context)
    {
        if (context.Compilation.GetTypeByMetadataName("Apia.Memory.Branch.Commit.Stale") is { } stale)
            context.RegisterOperationAction(
                statementContext => ReportUnreadCommit(statementContext, stale),
                OperationKind.ExpressionStatement
            );
    }

    private void ReportUnreadCommit(OperationAnalysisContext context, INamedTypeSymbol stale)
    {
        if (context.Operation is IExpressionStatementOperation { Operation: IAwaitOperation { Type: INamedTypeSymbol outcome } unread } &&
            outcome is { Name: "OneOf", ContainingNamespace.Name: "OneOf" } &&
            (
                outcome.TypeArguments.Contains(stale, SymbolEqualityComparer.Default) && CallsOrPasses(unread, outcome, "Commit") ||
                CallsOrPasses(unread, outcome, "CommitOr")
            )
        )
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, unread.Syntax.GetLocation())
            );
    }

    private static bool CallsOrPasses(IOperation operation, INamedTypeSymbol outcome, string name) =>
        operation is IInvocationOperation call && call.TargetMethod.Name == name ||
        operation is IMethodReferenceOperation reference && reference.Method.Name == name ||
        (operation is not IAnonymousFunctionOperation work || Gives(work, outcome)) &&
        operation.ChildOperations.Any(child => CallsOrPasses(child, outcome, name));

    private static bool Gives(IAnonymousFunctionOperation work, INamedTypeSymbol outcome) =>
        work.Symbol.ReturnType is INamedTypeSymbol task &&
        task.TypeArguments.Contains(outcome, SymbolEqualityComparer.Default);
}
