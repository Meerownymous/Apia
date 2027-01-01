# Apia.Snippers

The rules of [Apia](https://github.com/Meerownymous/Apia) for queries and warps. If you break a rule, the build shows
you the line.

There are two packages with the same rules. Install one of them where you write queries and warps:

| Package | A broken rule |
| --- | --- |
| `Apia.Snippers.Harsh` | fails the build |
| `Apia.Snippers.Tolerant` | is a warning |

```bash
dotnet add package Apia.Snippers.Harsh
```

## The rules

| Id | Rule |
| --- | --- |
| [APIA6001_ForeignTerms](https://github.com/Meerownymous/Apia/blob/main/docs/rules/APIA6001_ForeignTerms.md) | A query passes its own terms |
| [APIA6002_WarpTerms](https://github.com/Meerownymous/Apia/blob/main/docs/rules/APIA6002_WarpTerms.md) | A warp is made for the terms of its query |
| [APIA6003_UnhandedTerms](https://github.com/Meerownymous/Apia/blob/main/docs/rules/APIA6003_UnhandedTerms.md) | A query passes the terms it declares |

The package `Apia` itself brings three more rules, `APIA7001_AccumulatingMember` to `APIA7003_WarpRecall`. They always
warn. The general C# rules are in [Snippers](https://github.com/Meerownymous/Snippers), which has two packages as well.

## Change the severity of a rule

Your `.editorconfig` can set each rule to another severity, for the whole project or for a folder:

```ini
[*.cs]
dotnet_diagnostic.APIA6003_UnhandedTerms.severity = none
```

## What stops the build

| Id | When |
| --- | --- |
| `APIA901_PackageChoice` | the project has both packages |
| `APIA902_SkippedRules` | the project uses Harsh, and `RunAnalyzers` or `RunAnalyzersDuringBuild` switches the rules off |
