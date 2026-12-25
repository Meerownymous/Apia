using System.Collections;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Tests;

/// <summary>What one rule and the compiler report about a snippet.</summary>
// From the compiler, these are only errors.
public sealed class ReportedDiagnostics(DiagnosticAnalyzer rule, ISnippet snippet) : IEnumerable<Diagnostic>
{
    public IEnumerator<Diagnostic> GetEnumerator() =>
        CSharpCompilation.Create(
            "Snippet",
            [
                CSharpSyntaxTree.ParseText(snippet.Code())
            ],
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        ).WithAnalyzers([rule])
            .GetAllDiagnosticsAsync()
            .GetAwaiter()
            .GetResult()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error ||
                                 rule.SupportedDiagnostics.Any(known => known.Id == diagnostic.Id)
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>The assemblies that this process has loaded, which include xunit.</summary>
    private static IEnumerable<MetadataReference> References() =>
        $"{AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")}"
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));
}
