; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|--------------------
PROJFILES006 | Usage | Warning | Path.Combine discards the arguments before a fully qualified ProjectFiles path
PROJFILES007 | Style | Info | Combine a ProjectDirectory with the + operator
PROJFILES008 | Usage | Warning | A fully qualified ProjectFiles path is joined after other parts
PROJFILES009 | Style | Info | Use the generated property for a project file path
PROJFILES010 | Style | Info | Use the ProjectFile or ProjectDirectory member
