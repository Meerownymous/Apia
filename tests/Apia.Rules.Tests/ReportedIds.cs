using System.Collections;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Tests;

/// <summary>The ids of what one rule and the compiler report about a snippet.</summary>
// From the compiler, these are only errors.
public sealed class ReportedIds(DiagnosticAnalyzer rule, ISnippet snippet) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator() =>
        new ReportedDiagnostics(rule, snippet)
            .Select(diagnostic => diagnostic.Id)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
