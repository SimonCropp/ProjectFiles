namespace ProjectFiles.Analyzers;

/// <summary>
/// Reports two uses of Path.Combine with ProjectFiles paths:
/// <list type="bullet">
/// <item>PROJFILES006: a fully qualified ProjectFiles path (ProjectDirectory, ProjectFile,
/// SolutionDirectory, SolutionFile or GitRepoDirectory) follows other arguments. Path.Combine
/// discards everything before a rooted argument, so those arguments do nothing. The paths of
/// copied files are relative to the output directory, so they are not reported.</item>
/// <item>PROJFILES007: a ProjectDirectory combined with strings, directories or a file, which the
/// + operator does while keeping the result a ProjectDirectory or ProjectFile.</item>
/// </list>
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class PathCombineAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The diagnostic property holding the index of the fully qualified argument.
    /// </summary>
    public const string ArgumentIndexKey = "ArgumentIndex";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        DiagnosticDescriptors.PROJFILES006,
        DiagnosticDescriptors.PROJFILES007
    ];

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
        });
    }

    static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, ProjectFilesSymbols symbols)
    {
        var invocation = (InvocationExpressionSyntax) context.Node;
        var arguments = invocation.ArgumentList.Arguments;

        if (arguments.Count < 2 ||
            !ProjectFilesSymbols.IsNamed(invocation.Expression, "Combine"))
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

        if (ReportFullyQualified(context, invocation, symbols, DiagnosticDescriptors.PROJFILES006))
        {
            return;
        }

        ReportDirectoryCombine(context, invocation, symbols);
    }

    /// <summary>
    /// Reports the last fully qualified argument after the first, with its index.
    /// </summary>
    internal static bool ReportFullyQualified(SyntaxNodeAnalysisContext context, InvocationExpressionSyntax invocation, ProjectFilesSymbols symbols, DiagnosticDescriptor descriptor)
    {
        var arguments = invocation.ArgumentList.Arguments;

        // Path.Combine starts again from the last rooted argument. The first argument has
        // nothing before it to discard.
        for (var index = arguments.Count - 1; index > 0; index--)
        {
            var expression = arguments[index].Expression;
            if (!symbols.IsFullyQualified(expression, context.SemanticModel, context.CancellationToken))
            {
                continue;
            }

            var properties = ImmutableDictionary<string, string?>.Empty
                .Add(ArgumentIndexKey, index.ToString(CultureInfo.InvariantCulture));
            context.ReportDiagnostic(
                Diagnostic.Create(
                    descriptor,
                    invocation.GetLocation(),
                    properties,
                    expression.ToString()));
            return true;
        }

        return false;
    }

    static void ReportDirectoryCombine(SyntaxNodeAnalysisContext context, InvocationExpressionSyntax invocation, ProjectFilesSymbols symbols)
    {
        var semanticModel = context.SemanticModel;
        var cancel = context.CancellationToken;
        var arguments = invocation.ArgumentList.Arguments;

        var directory = arguments[0].Expression;
        if (!symbols.IsDirectory(semanticModel.GetTypeInfo(directory, cancel).Type))
        {
            return;
        }

        // + is left associative. ProjectDirectory + string and ProjectDirectory + ProjectDirectory
        // give a ProjectDirectory, and ProjectDirectory + ProjectFile gives a ProjectFile. Nothing
        // joins onto a ProjectFile, so a file can only be the last argument.
        var last = arguments.Count - 1;
        for (var index = 1; index <= last; index++)
        {
            var expression = arguments[index].Expression;
            var type = semanticModel.GetTypeInfo(expression, cancel).Type;
            if (symbols.IsDirectory(type))
            {
                continue;
            }

            if (symbols.IsFile(type))
            {
                if (index == last)
                {
                    continue;
                }

                return;
            }

            if (type?.SpecialType != SpecialType.System_String)
            {
                return;
            }

            // Path.Combine discards everything before a rooted path, but + appends it
            var constant = semanticModel.GetConstantValue(expression, cancel);
            if (constant is {HasValue: true, Value: string value} &&
                ProjectFilesSymbols.IsRooted(value))
            {
                return;
            }
        }

        context.ReportDiagnostic(
            Diagnostic.Create(
                DiagnosticDescriptors.PROJFILES007,
                invocation.GetLocation(),
                directory.ToString()));
    }
}
