using System.Collections;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Tests;

/// <summary>
/// The ids a snippet compiles with under one rule: the rule's diagnostics and any error of the compiler.
/// </summary>
public sealed class ReportedIds(DiagnosticAnalyzer rule, ISnippet snippet) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator() =>
        new ReportedDiagnostics(rule, snippet)
            .Select(diagnostic => diagnostic.Id)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
