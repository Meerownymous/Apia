using System.Collections;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Tests;

/// <summary>
/// The ids a snippet compiles with under one rule: the rule's diagnostics and any error of the compiler.
/// </summary>
public sealed class ReportedIds(DiagnosticAnalyzer rule, string snippet) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator() =>
        CSharpCompilation.Create(
            "Snippet",
            [
                CSharpSyntaxTree.ParseText(snippet)
            ],
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        ).WithAnalyzers([rule])
            .GetAllDiagnosticsAsync()
            .GetAwaiter()
            .GetResult()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error ||
                                 rule.SupportedDiagnostics.Any(known => known.Id == diagnostic.Id)
            ).Select(diagnostic => diagnostic.Id)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>The assemblies this process runs on, xunit among them.</summary>
    private static IEnumerable<MetadataReference> References() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));
}
