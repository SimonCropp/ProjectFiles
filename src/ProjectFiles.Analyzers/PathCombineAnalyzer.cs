namespace ProjectFiles.Analyzers;

/// <summary>
/// Reports Path.Combine calls where a fully qualified ProjectFiles path (ProjectDirectory,
/// ProjectFile, SolutionDirectory, SolutionFile or GitRepoDirectory) follows other arguments.
/// Path.Combine discards everything before a rooted argument, so those arguments do nothing.
/// The paths of copied files are relative to the output directory, so they are not reported.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class PathCombineAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The diagnostic property holding the index of the fully qualified argument.
    /// </summary>
    public const string ArgumentIndexKey = "ArgumentIndex";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.PROJFILES006];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            // The generated class is internal to the assembly being compiled, so only that
            // assembly is searched. Without it there is nothing to report.
            var projectFiles = start.Compilation.Assembly.GetTypeByMetadataName("ProjectFilesGenerator.ProjectFiles");
            if (projectFiles == null)
            {
                return;
            }

            start.RegisterSyntaxNodeAction(
                _ => AnalyzeInvocation(_, projectFiles),
                SyntaxKind.InvocationExpression);
        });
    }

    static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, INamedTypeSymbol projectFiles)
    {
        var invocation = (InvocationExpressionSyntax) context.Node;
        var arguments = invocation.ArgumentList.Arguments;

        // Checked on the syntax first, so most invocations are skipped without binding
        if (arguments.Count < 2 ||
            !IsNamedCombine(invocation.Expression))
        {
            return;
        }

        // Named arguments can be in any order, so their position is not the parameter position
        if (arguments.Any(_ => _.NameColon != null))
        {
            return;
        }

        var semanticModel = context.SemanticModel;
        var cancel = context.CancellationToken;
        if (semanticModel.GetSymbolInfo(invocation, cancel).Symbol is not IMethodSymbol method ||
            !IsPathCombine(method))
        {
            return;
        }

        // Path.Combine starts again from the last rooted argument. The first argument has
        // nothing before it to discard.
        for (var index = arguments.Count - 1; index > 0; index--)
        {
            var expression = arguments[index].Expression;
            if (!IsFullyQualified(expression, semanticModel, projectFiles, cancel))
            {
                continue;
            }

            var properties = ImmutableDictionary<string, string?>.Empty
                .Add(ArgumentIndexKey, index.ToString(CultureInfo.InvariantCulture));
            context.ReportDiagnostic(
                Diagnostic.Create(
                    DiagnosticDescriptors.PROJFILES006,
                    invocation.GetLocation(),
                    properties,
                    expression.ToString()));
            return;
        }
    }

    static bool IsNamedCombine(ExpressionSyntax expression) =>
        expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText == "Combine",
            // using static System.IO.Path;
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText == "Combine",
            _ => false
        };

    static bool IsPathCombine(IMethodSymbol method) =>
        method is
        {
            Name: "Combine",
            ContainingType:
            {
                Name: "Path",
                ContainingNamespace:
                {
                    Name: "IO",
                    ContainingNamespace:
                    {
                        Name: "System",
                        ContainingNamespace.IsGlobalNamespace: true
                    }
                }
            }
        };

    static bool IsFullyQualified(ExpressionSyntax expression, SemanticModel semanticModel, INamedTypeSymbol projectFiles, Cancel cancel)
    {
        // ProjectFiles.ProjectDirectory.Path and .FullPath are the same fully qualified path
        if (expression is MemberAccessExpressionSyntax {Name.Identifier.ValueText: "Path" or "FullPath"} memberAccess &&
            semanticModel.GetSymbolInfo(memberAccess, cancel).Symbol is IPropertySymbol)
        {
            expression = memberAccess.Expression;
        }

        if (semanticModel.GetSymbolInfo(expression, cancel).Symbol is not IPropertySymbol {IsStatic: true} property ||
            !SymbolEqualityComparer.Default.Equals(property.ContainingType, projectFiles))
        {
            return false;
        }

        // The generator reports a copied file or directory that would take one of these names,
        // so on ProjectFiles they only ever hold the paths MSBuild supplies, which are rooted.
        return property.Name is
            "ProjectDirectory" or
            "ProjectFile" or
            "SolutionDirectory" or
            "SolutionFile" or
            "GitRepoDirectory";
    }
}
