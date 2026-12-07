namespace ProjectFiles.Analyzers;

/// <summary>
/// PROJFILES008: a fully qualified ProjectFiles path (ProjectDirectory, ProjectFile,
/// SolutionDirectory, SolutionFile or GitRepoDirectory) joined after other parts by Path.Join or
/// the ProjectDirectory and ProjectFile + operators. Unlike Path.Combine, neither starts again
/// from a rooted path, so the result is broken, such as "prefix/C:/Projects/MyApp/".
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class FullyQualifiedJoinAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.PROJFILES008];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var symbols = ProjectFilesSymbols.Find(start.Compilation);
            if (symbols == null)
            {
                return;
            }

            start.RegisterSyntaxNodeAction(
                _ => AnalyzeInvocation(_, symbols),
                SyntaxKind.InvocationExpression);
            start.RegisterSyntaxNodeAction(
                _ => AnalyzeAdd(_, symbols),
                SyntaxKind.AddExpression);
        });
    }

    static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, ProjectFilesSymbols symbols)
    {
        var invocation = (InvocationExpressionSyntax) context.Node;
        var arguments = invocation.ArgumentList.Arguments;

        if (arguments.Count < 2 ||
            !ProjectFilesSymbols.IsNamed(invocation.Expression, "Join"))
        {
            return;
        }

        // Named arguments can be in any order, so their position is not the parameter position
        if (arguments.Any(_ => _.NameColon != null))
        {
            return;
        }

        if (context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol is not IMethodSymbol method ||
            !ProjectFilesSymbols.IsSystemIO(method, "Path"))
        {
            return;
        }

        PathCombineAnalyzer.ReportFullyQualified(context, invocation, symbols, DiagnosticDescriptors.PROJFILES008);
    }

    static void AnalyzeAdd(SyntaxNodeAnalysisContext context, ProjectFilesSymbols symbols)
    {
        var binary = (BinaryExpressionSyntax) context.Node;
        var semanticModel = context.SemanticModel;
        var cancel = context.CancellationToken;

        // Only the property itself, so the operator gives the property's type (string +
        // ProjectDirectory and ProjectDirectory + ProjectDirectory give a ProjectDirectory,
        // string + ProjectFile and ProjectDirectory + ProjectFile give a ProjectFile) and the
        // fix can replace the whole expression with it
        if (!symbols.IsFullyQualifiedProperty(binary.Right, semanticModel, cancel))
        {
            return;
        }

        // Only the ProjectDirectory and ProjectFile operators join. These win over string
        // concatenation, so "Project: " + ProjectFiles.ProjectDirectory joins too, giving
        // "Project: /C:/Projects/MyApp/".
        if (semanticModel.GetSymbolInfo(binary, cancel).Symbol is not IMethodSymbol {MethodKind: MethodKind.UserDefinedOperator} method ||
            !(SymbolEqualityComparer.Default.Equals(method.ContainingType, symbols.ProjectDirectory) ||
              SymbolEqualityComparer.Default.Equals(method.ContainingType, symbols.ProjectFile)))
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(
                DiagnosticDescriptors.PROJFILES008,
                binary.GetLocation(),
                binary.Right.ToString()));
    }
}
