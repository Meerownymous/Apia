using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Apia.Rules.Types;

namespace Apia.Rules.Testing;

/// <summary>
/// Reports a test that asserts more than once. A call of a helper that asserts counts as an assertion, and so does
/// Assert.Multiple beside the assertions it holds.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TestAssertionRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA5002",
        "A test asserts once",
        "'{0}' asserts {1} times. A test asserts once: split it into one test for each fact, or state the facts as one value and compare that. A helper that asserts counts, and so does Assert.Multiple.",
        "Testing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
            start.RegisterSymbolAction(symbol => Analyze(symbol, start.Compilation), SymbolKind.Method)
        );
    }

    private void Analyze(SymbolAnalysisContext context, Compilation compilation)
    {
        var test = (IMethodSymbol)context.Symbol;
        if (test.IsTest())
            foreach (var count in
                test.DeclaringSyntaxReferences
                    .Select(reference =>
                        new AssertingCalls(
                            compilation,
                            reference.GetSyntax(context.CancellationToken)
                        )
                            .Count()
                    )
                    .Where(count => count > 1)
            )
                context.ReportDiagnostic(
                    Diagnostic.Create(descriptor, test.Locations[0], test.Name, count)
                );
    }
}
