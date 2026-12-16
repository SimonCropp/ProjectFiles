using System.Runtime.CompilerServices;

namespace ProjectFiles.Analyzers;

/// <summary>
/// PROJFILES009: a string literal passed as a path to a System.IO API, such as
/// File.ReadAllText("Config/appsettings.json"), that matches a file or directory ProjectFiles
/// generates a property for. Both are relative to the same directory, so the property gives the
/// same path. A literal resolved from another path, such as a later Path.Combine segment, is only
/// matched when that path is the output or project directory.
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
                _ => AnalyzeLiteral(_, paths, symbols),
                SyntaxKind.StringLiteralExpression);
        });
    }

    static void AnalyzeLiteral(SyntaxNodeAnalysisContext context, Lazy<Dictionary<string, string>> paths, ProjectFilesSymbols symbols)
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

        if (context.SemanticModel.GetSymbolInfo(call, context.CancellationToken).Symbol is not IMethodSymbol
            {
                ContainingType.ContainingNamespace:
                {
                    Name: "IO",
                    ContainingNamespace:
                    {
                        Name: "System",
                        ContainingNamespace.IsGlobalNamespace: true
                    }
                }
            } method)
        {
            return;
        }

        var parameter = FindParameter(argument, argumentList, method);
        if (parameter == null ||
            !IsPathParameter(parameter) ||
            !IsResolvedFromRoot(argument, parameter, argumentList, method, context.SemanticModel, symbols, context.CancellationToken))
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
            parameters[^1].IsParams)
        {
            return parameters[^1];
        }

        return null;
    }

    /// <summary>
    /// Whether the path is resolved from the directory the generated paths are relative to. Most
    /// System.IO paths are resolved from the current directory, as a generated path is. A few are
    /// resolved from another path instead, and then the literal names a different file unless
    /// that path is the output directory the files are copied to, or the project directory they
    /// are copied from.
    /// </summary>
    static bool IsResolvedFromRoot(ArgumentSyntax argument, IParameterSymbol parameter, BaseArgumentListSyntax argumentList, IMethodSymbol method, SemanticModel semanticModel, ProjectFilesSymbols symbols, Cancel cancel)
    {
        // a symbolic link target is resolved from the directory of the link
        // (File.CreateSymbolicLink, Directory.CreateSymbolicLink, FileSystemInfo.CreateAsSymbolicLink)
        if (parameter.Name == "pathToTarget")
        {
            return false;
        }

        var type = method.ContainingType.Name;

        // resolved from that directory
        if (type == "DirectoryInfo" &&
            method.Name == "CreateSubdirectory")
        {
            return false;
        }

        if (type != "Path")
        {
            return true;
        }

        var basePath = BasePath(argument, parameter, argumentList, method);
        if (basePath == null)
        {
            return true;
        }

        return IsRoot(basePath.Expression, semanticModel, symbols, cancel);
    }

    // The argument a Path method resolves this one from: the segment before it in Path.Combine and
    // Path.Join, or the basePath of Path.GetFullPath. Null when there is none.
    static ArgumentSyntax? BasePath(ArgumentSyntax argument, IParameterSymbol parameter, BaseArgumentListSyntax argumentList, IMethodSymbol method)
    {
        if (method.Name == "GetFullPath")
        {
            if (parameter.Name != "path")
            {
                return null;
            }

            return ArgumentFor(method.Parameters.FirstOrDefault(_ => _.Name == "basePath"), argumentList, method);
        }

        if (method.Name is not ("Combine" or "Join"))
        {
            return null;
        }

        // the expanded form of params: the argument written before it
        if (parameter.IsParams)
        {
            var index = argumentList.Arguments.IndexOf(argument);
            if (index == 0)
            {
                return null;
            }

            return argumentList.Arguments[index - 1];
        }

        if (parameter.Ordinal == 0)
        {
            return null;
        }

        return ArgumentFor(method.Parameters[parameter.Ordinal - 1], argumentList, method);
    }

    static ArgumentSyntax? ArgumentFor(IParameterSymbol? parameter, BaseArgumentListSyntax argumentList, IMethodSymbol method)
    {
        if (parameter == null)
        {
            return null;
        }

        return argumentList.Arguments.FirstOrDefault(_ => SymbolEqualityComparer.Default.Equals(FindParameter(_, argumentList, method), parameter));
    }

    /// <summary>
    /// AppContext.BaseDirectory or AppDomain.BaseDirectory, the output directory the files are
    /// copied to, or ProjectFiles.ProjectDirectory, the project directory they are copied from.
    /// </summary>
    static bool IsRoot(ExpressionSyntax expression, SemanticModel semanticModel, ProjectFilesSymbols symbols, Cancel cancel)
    {
        // ProjectFiles.ProjectDirectory.Path and .FullPath are the same directory
        if (expression is MemberAccessExpressionSyntax {Name.Identifier.ValueText: "Path" or "FullPath"} memberAccess &&
            semanticModel.GetSymbolInfo(memberAccess, cancel).Symbol is IPropertySymbol)
        {
            expression = memberAccess.Expression;
        }

        if (semanticModel.GetSymbolInfo(expression, cancel).Symbol is not IPropertySymbol property)
        {
            return false;
        }

        if (property is {IsStatic: true, Name: "ProjectDirectory"})
        {
            return SymbolEqualityComparer.Default.Equals(property.ContainingType, symbols.ProjectFiles);
        }

        return property is
        {
            Name: "BaseDirectory",
            ContainingType:
            {
                Name: "AppContext" or "AppDomain",
                ContainingNamespace:
                {
                    Name: "System",
                    ContainingNamespace.IsGlobalNamespace: true
                }
            }
        };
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
            TypeArguments:
            [
                {
                    SpecialType: SpecialType.System_String
                }
            ]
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

    // The map for each generated ProjectFiles.g.cs. The IDE keeps that tree from one edit to the
    // next while the manifest is unchanged, and walking every generated member again for each
    // edit cost about 5 µs a copied file.
    static ConditionalWeakTable<SyntaxTree, Dictionary<string, string>> pathsByTree = new();

    /// <summary>
    /// The path of every generated file and directory, mapped to its member path below
    /// ProjectFiles. Read from the generated syntax: new("Config/appsettings.json") for a file,
    /// and a ProjectDirectory("Config") base for a directory.
    /// </summary>
    static Dictionary<string, string> GeneratedPaths(ProjectFilesSymbols symbols)
    {
        var tree = SoleTree(symbols);
        if (tree == null)
        {
            return BuildPaths(symbols);
        }

        return pathsByTree.GetValue(tree, _ => BuildPaths(symbols));
    }

    /// <summary>
    /// The one tree that declares ProjectFiles and every type in ProjectFilesGenerator.Types, the
    /// generated directories. Every member the map is read from is then declared there, since a
    /// nested directory type can only be declared inside its containing one, so the map follows
    /// from that tree alone. Null when one of them has another declaration, such as a partial of
    /// the user's adding a file, and the map has to be read from the symbols again.
    /// </summary>
    static SyntaxTree? SoleTree(ProjectFilesSymbols symbols)
    {
        if (symbols.ProjectFiles.DeclaringSyntaxReferences is not [var reference])
        {
            return null;
        }

        var tree = reference.SyntaxTree;
        foreach (var directories in symbols.ProjectFiles.ContainingNamespace.GetNamespaceMembers())
        {
            if (directories.Name != "Types")
            {
                continue;
            }

            foreach (var directory in directories.GetTypeMembers())
            {
                if (directory.DeclaringSyntaxReferences is not [var directoryReference] ||
                    directoryReference.SyntaxTree != tree)
                {
                    return null;
                }
            }
        }

        return tree;
    }

    static Dictionary<string, string> BuildPaths(ProjectFilesSymbols symbols)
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
