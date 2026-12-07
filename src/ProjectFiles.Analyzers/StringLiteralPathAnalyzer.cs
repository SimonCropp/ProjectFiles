namespace ProjectFiles.Analyzers;

/// <summary>
/// PROJFILES009: a string literal passed as a path to a System.IO API, such as
/// File.ReadAllText("Config/appsettings.json"), that matches a file or directory ProjectFiles
/// generates a property for. Both are relative to the same directory, so the property gives the
/// same path.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class StringLiteralPathAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The diagnostic property holding the member path below ProjectFiles, such as
    /// Config.appsettings_json.
    /// </summary>
    public const string MemberKey = "Member";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.PROJFILES009];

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

            // Built on the first string literal that needs it
            var paths = new Lazy<Dictionary<string, string>>(() => GeneratedPaths(symbols));
            start.RegisterSyntaxNodeAction(
                _ => AnalyzeLiteral(_, paths),
                SyntaxKind.StringLiteralExpression);
        });
    }

    static void AnalyzeLiteral(SyntaxNodeAnalysisContext context, Lazy<Dictionary<string, string>> paths)
    {
        var literal = (LiteralExpressionSyntax) context.Node;
        if (literal.Parent is not ArgumentSyntax
            {
                Parent: BaseArgumentListSyntax
                {
                    Parent: { } call and (InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax)
                } argumentList
            } argument)
        {
            return;
        }

        var text = literal.Token.ValueText;
        if (!paths.Value.TryGetValue(Normalize(text), out var member))
        {
            return;
        }

        if (context.SemanticModel.GetSymbolInfo(call, context.CancellationToken).Symbol is not IMethodSymbol {ContainingType.ContainingNamespace: {
                Name: "IO",
                ContainingNamespace:
                {
                    Name: "System",
                    ContainingNamespace.IsGlobalNamespace: true
                }
            }} method)
        {
            return;
        }

        var parameter = FindParameter(argument, argumentList, method);
        if (parameter == null ||
            !IsPathParameter(parameter))
        {
            return;
        }

        var properties = ImmutableDictionary<string, string?>.Empty
            .Add(MemberKey, member);
        context.ReportDiagnostic(
            Diagnostic.Create(
                DiagnosticDescriptors.PROJFILES009,
                literal.GetLocation(),
                properties,
                text,
                $"ProjectFiles.{member}"));
    }

    static IParameterSymbol? FindParameter(ArgumentSyntax argument, BaseArgumentListSyntax argumentList, IMethodSymbol method)
    {
        var parameters = method.Parameters;
        if (argument.NameColon != null)
        {
            return parameters.FirstOrDefault(_ => _.Name == argument.NameColon.Name.Identifier.ValueText);
        }

        var index = argumentList.Arguments.IndexOf(argument);
        if (index < parameters.Length)
        {
            return parameters[index];
        }

        // the expanded form of params, such as the fifth argument of Path.Combine
        if (parameters.Length > 0 &&
            parameters[parameters.Length - 1].IsParams)
        {
            return parameters[parameters.Length - 1];
        }

        return null;
    }

    // path, path1, paths, sourceFileName, fileName and so on
    static bool IsPathParameter(IParameterSymbol parameter)
    {
        var name = parameter.Name;
        if (name.IndexOf("path", StringComparison.OrdinalIgnoreCase) < 0 &&
            !name.EndsWith("FileName", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (parameter.Type.SpecialType == SpecialType.System_String)
        {
            return true;
        }

        if (!parameter.IsParams)
        {
            return false;
        }

        // params string[]
        if (parameter.Type is IArrayTypeSymbol {ElementType.SpecialType: SpecialType.System_String})
        {
            return true;
        }

        // params ReadOnlySpan<string>, which Path.Combine and Path.Join have from .NET 9
        return parameter.Type is INamedTypeSymbol
        {
            TypeArguments: [
            {
                SpecialType: SpecialType.System_String
            }]
        };
    }

    // The generator writes paths with forward slashes and no trailing slash
    static string Normalize(string path)
    {
        path = path.Replace('\\', '/');
        while (path.StartsWith("./", StringComparison.Ordinal))
        {
            path = path.Substring(2);
        }

        return path.TrimEnd('/');
    }

    /// <summary>
    /// The path of every generated file and directory, mapped to its member path below
    /// ProjectFiles. Read from the generated syntax: new("Config/appsettings.json") for a file,
    /// and a ProjectDirectory("Config") base for a directory.
    /// </summary>
    static Dictionary<string, string> GeneratedPaths(ProjectFilesSymbols symbols)
    {
        var paths = new Dictionary<string, string>(StringComparer.Ordinal);
        var visited = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        AddMembers(symbols.ProjectFiles, "", paths, visited, symbols);
        return paths;
    }

    static void AddMembers(INamedTypeSymbol type, string prefix, Dictionary<string, string> paths, HashSet<INamedTypeSymbol> visited, ProjectFilesSymbols symbols)
    {
        if (!visited.Add(type))
        {
            return;
        }

        foreach (var property in type.GetMembers().OfType<IPropertySymbol>())
        {
            // the fully qualified MSBuild paths are not copied files
            if (prefix.Length == 0 &&
                ProjectFilesSymbols.IsFullyQualifiedName(property.Name))
            {
                continue;
            }

            var member = prefix + EscapeKeyword(property.Name);
            if (symbols.IsFile(property.Type))
            {
                Add(paths, FilePath(property), member);
                continue;
            }

            if (property.Type is INamedTypeSymbol directory &&
                symbols.IsDirectory(directory) &&
                !SymbolEqualityComparer.Default.Equals(directory, symbols.ProjectDirectory))
            {
                Add(paths, DirectoryPath(directory), member);
                AddMembers(directory, member + ".", paths, visited, symbols);
            }
        }
    }

    static void Add(Dictionary<string, string> paths, string? path, string member)
    {
        if (path != null &&
            !paths.ContainsKey(path))
        {
            paths.Add(path, member);
        }
    }

    // public ProjectFile appsettings_json { get; } = new("Config/appsettings.json");
    static string? FilePath(IPropertySymbol property)
    {
        foreach (var reference in property.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is PropertyDeclarationSyntax
                {
                    Initializer.Value: BaseObjectCreationExpressionSyntax
                    {
                        ArgumentList.Arguments:
                        [
                            {
                                Expression: LiteralExpressionSyntax literal
                            }
                        ]
                    }
                })
            {
                return literal.Token.ValueText;
            }
        }

        return null;
    }

    // partial class ConfigType() : ProjectDirectory("Config")
    static string? DirectoryPath(INamedTypeSymbol directory)
    {
        foreach (var reference in directory.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is not ClassDeclarationSyntax {BaseList: { } baseList})
            {
                continue;
            }

            foreach (var baseType in baseList.Types)
            {
                if (baseType is PrimaryConstructorBaseTypeSyntax
                    {
                        ArgumentList.Arguments:
                        [
                            {
                                Expression: LiteralExpressionSyntax literal
                            }
                        ]
                    })
                {
                    return literal.Token.ValueText;
                }
            }
        }

        return null;
    }

    // a directory named class generates a property declared as @class
    static string EscapeKeyword(string name)
    {
        if (SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None)
        {
            return name;
        }

        return $"@{name}";
    }
}
