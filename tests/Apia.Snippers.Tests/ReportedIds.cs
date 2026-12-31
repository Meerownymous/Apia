using System.Collections;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Snippers.Tests;

/// <summary>Ids of what a rule and the compiler report about a snippet.</summary>
// From the compiler, it includes only errors.
public sealed class ReportedIds(DiagnosticAnalyzer rule, ISnippet snippet) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator() =>
        new ReportedDiagnostics(rule, snippet)
            .Select(diagnostic => diagnostic.Id)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
