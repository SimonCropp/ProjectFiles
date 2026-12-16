namespace ProjectFiles.Analyzers;

/// <summary>
/// The types the generator emits into the compilation, and checks shared by the analyzers.
/// </summary>
class ProjectFilesSymbols
{
    public INamedTypeSymbol ProjectFiles { get; }
    public INamedTypeSymbol ProjectDirectory { get; }
    public INamedTypeSymbol ProjectFile { get; }

    ProjectFilesSymbols(INamedTypeSymbol projectFiles, INamedTypeSymbol projectDirectory, INamedTypeSymbol projectFile)
    {
        ProjectFiles = projectFiles;
        ProjectDirectory = projectDirectory;
        ProjectFile = projectFile;
    }

    // The generated types are internal to the assembly being compiled, so only that assembly is
    // searched. Without them there is nothing to report.
    public static ProjectFilesSymbols? Find(Compilation compilation)
    {
        var assembly = compilation.Assembly;
        var projectFiles = assembly.GetTypeByMetadataName("ProjectFilesGenerator.ProjectFiles");
        var projectDirectory = assembly.GetTypeByMetadataName("ProjectFilesGenerator.ProjectDirectory");
        var projectFile = assembly.GetTypeByMetadataName("ProjectFilesGenerator.ProjectFile");
        if (projectFiles == null ||
            projectDirectory == null ||
            projectFile == null)
        {
            return null;
        }

        return new(projectFiles, projectDirectory, projectFile);
    }

    // Generated directories (the type of ProjectFiles.Config, say) derive from ProjectDirectory
    public bool IsDirectory(ITypeSymbol? type) =>
        InheritsFrom(type, ProjectDirectory);

    public bool IsFile(ITypeSymbol? type) =>
        InheritsFrom(type, ProjectFile);

    /// <summary>
    /// ProjectFiles.ProjectDirectory, ProjectFile, SolutionDirectory, SolutionFile or
    /// GitRepoDirectory, or the .Path or .FullPath of one.
    /// </summary>
    public bool IsFullyQualified(ExpressionSyntax expression, SemanticModel semanticModel, Cancel cancel)
    {
        // ProjectFiles.ProjectDirectory.Path and .FullPath are the same fully qualified path
        if (expression is MemberAccessExpressionSyntax {Name.Identifier.ValueText: "Path" or "FullPath"} memberAccess &&
            semanticModel.GetSymbolInfo(memberAccess, cancel).Symbol is IPropertySymbol)
        {
            expression = memberAccess.Expression;
        }

        return IsFullyQualifiedProperty(expression, semanticModel, cancel);
    }

    /// <summary>
    /// ProjectFiles.ProjectDirectory, ProjectFile, SolutionDirectory, SolutionFile or GitRepoDirectory.
    /// </summary>
    public bool IsFullyQualifiedProperty(ExpressionSyntax expression, SemanticModel semanticModel, Cancel cancel)
    {
        // The right side of every + reaches here, arithmetic included, so the name is checked first
        if (!IsFullyQualifiedName(PropertyName(expression)))
        {
            return false;
        }

        if (semanticModel.GetSymbolInfo(expression, cancel).Symbol is not IPropertySymbol {IsStatic: true} property ||
            !SymbolEqualityComparer.Default.Equals(property.ContainingType, ProjectFiles))
        {
            return false;
        }

        return IsFullyQualifiedName(property.Name);
    }

    // The name an expression reads a property by, seen through parentheses and !, or "" when it
    // cannot be a property read: ProjectFiles.ProjectDirectory, or ProjectDirectory with a using static
    static string PropertyName(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    continue;
                case PostfixUnaryExpressionSyntax suppressed when suppressed.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = suppressed.Operand;
                    continue;
                case MemberAccessExpressionSyntax memberAccess:
                    return memberAccess.Name.Identifier.ValueText;
                case IdentifierNameSyntax identifier:
                    return identifier.Identifier.ValueText;
                default:
                    return "";
            }
        }
    }

    // The generator reports a copied file or directory that would take one of these names, so on
    // ProjectFiles they only ever hold the paths MSBuild supplies, which are rooted.
    public static bool IsFullyQualifiedName(string name) =>
        name is
            "ProjectDirectory" or
            "ProjectFile" or
            "SolutionDirectory" or
            "SolutionFile" or
            "GitRepoDirectory";

    /// <summary>
    /// Whether a member named <paramref name="name"/>, looked up on <paramref name="type"/>, is the
    /// one declared by <paramref name="template"/>. A generated directory hides an inherited member
    /// when it has a file or subdirectory of that name (Docs/Info gives DocsType a new Info).
    /// </summary>
    public static bool IsInheritedMember(ITypeSymbol type, string name, INamedTypeSymbol template)
    {
        var current = type;
        while (current != null)
        {
            if (!current.GetMembers(name).IsEmpty)
            {
                return SymbolEqualityComparer.Default.Equals(current, template);
            }

            current = current.BaseType;
        }

        return false;
    }

    public static bool InheritsFrom(ITypeSymbol? type, INamedTypeSymbol baseType)
    {
        while (type != null)
        {
            if (SymbolEqualityComparer.Default.Equals(type, baseType))
            {
                return true;
            }

            type = type.BaseType;
        }

        return false;
    }

    // Checked on the syntax first, so most invocations are skipped without binding
    public static bool IsNamed(ExpressionSyntax expression, string name) =>
        expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText == name,
            // using static System.IO.Path;
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText == name,
            _ => false
        };

    // A member of a type in System.IO, such as Path.Combine or File.ReadAllText
    public static bool IsSystemIO(ISymbol symbol, string typeName) =>
        symbol.ContainingType is
        {
            ContainingNamespace:
            {
                Name: "IO",
                ContainingNamespace:
                {
                    Name: "System",
                    ContainingNamespace.IsGlobalNamespace: true
                }
            }
        } containingType &&
        containingType.Name == typeName;

    // Rooted on any platform: /path, \path, \\server\share or C:\path
    public static bool IsRooted(string path)
    {
        if (path.Length > 0 &&
            path[0] is '/' or '\\')
        {
            return true;
        }

        return path.Length > 1 &&
               path[1] == ':';
    }
}
