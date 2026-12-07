; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|--------------------
PROJFILES006 | Usage | Warning | Path.Combine discards the arguments before a fully qualified ProjectFiles path
PROJFILES007 | Style | Info | Combine a ProjectDirectory with the + operator
