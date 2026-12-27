using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Apia.Modelling;

/// <summary>Rule that warns if the outcome of a commit is not read.</summary>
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

    /// <summary>Reports commits whose outcome is not read.</summary>
    private void AnalyzeCompilation(CompilationStartAnalysisContext context)
    {
        if (context.Compilation.GetTypeByMetadataName("Apia.Memory.Branch.Commit.Stale") is { } stale)
            context.RegisterOperationAction(
                statementContext => ReportUnreadCommit(statementContext, stale),
                OperationKind.ExpressionStatement
            );
    }

    /// <summary>Reports the statement if it awaits a commit and ignores its outcome.</summary>
    private void ReportUnreadCommit(OperationAnalysisContext context, INamedTypeSymbol stale)
    {
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        if (context.Operation is IExpressionStatementOperation { Operation: IAwaitOperation { Type: INamedTypeSymbol outcome } unread } &&
#pragma warning restore STRICT1022
            outcome is { Name: "OneOf", ContainingNamespace.Name: "OneOf" } &&
            outcome.TypeArguments.Contains(stale, SymbolEqualityComparer.Default) &&
            Commits(unread)
        )
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, unread.Syntax.GetLocation())
            );
    }

    /// <summary>Whether the operation calls Commit, or passes it on as a method.</summary>
    private static bool Commits(IOperation operation) =>
        // Roslyn tells symbols and operations apart by their class alone.
#pragma warning disable STRICT1022
        operation is IInvocationOperation { TargetMethod.Name: "Commit" } or IMethodReferenceOperation { Method.Name: "Commit" } ||
        operation is not IAnonymousFunctionOperation && operation.ChildOperations.Any(Commits);
#pragma warning restore STRICT1022
}
