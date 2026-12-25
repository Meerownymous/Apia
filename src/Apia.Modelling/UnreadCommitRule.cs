using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Modelling;

/// <summary>Warns of a commit whose outcome nothing reads.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnreadCommitRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA7002",
        "The outcome of a commit is read",
        "This commit may be Stale, and then nothing was written. Answer it with Match, or leave it to an exception "
        + "with CommitOrThrow.",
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
        context.RegisterCompilationStartAction(AnalyzeCompilation);
    }

    /// <summary>Reports every commit of the compilation whose outcome nothing reads.</summary>
    private void AnalyzeCompilation(CompilationStartAnalysisContext context)
    {
        if (context.Compilation.GetTypeByMetadataName("Apia.Memory.Branch.Commit.Stale") is { } stale)
            context.RegisterOperationAction(
                statementContext => ReportUnreadCommit(statementContext, stale),
                OperationKind.ExpressionStatement
            );
    }

    /// <summary>Reports the statement where it awaits a commit that may be Stale, and drops its outcome.</summary>
    private void ReportUnreadCommit(OperationAnalysisContext context, INamedTypeSymbol stale)
    {
        if (context.Operation is IExpressionStatementOperation { Operation: IAwaitOperation { Type: INamedTypeSymbol outcome } unread } &&
            outcome is { Name: "OneOf", ContainingNamespace.Name: "OneOf" } &&
            outcome.TypeArguments.Contains(stale, SymbolEqualityComparer.Default) &&
            Commits(unread)
        )
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, unread.Syntax.GetLocation())
            );
    }

    /// <summary>Whether the operation calls a Commit or hands one on, as Then takes it.</summary>
    private static bool Commits(IOperation operation) =>
        operation is IInvocationOperation { TargetMethod.Name: "Commit" } or IMethodReferenceOperation { Method.Name: "Commit" } ||
        operation is not IAnonymousFunctionOperation && operation.ChildOperations.Any(Commits);
}
