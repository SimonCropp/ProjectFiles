namespace ProjectFiles.Analyzers;

/// <summary>
/// PROJFILES010: a System.IO call on a ProjectFile or ProjectDirectory that one of its members does:
/// <list type="bullet">
/// <item>File.ReadAllText(file) and the other File methods with a ProjectFile method of the same
/// name, return type and remaining parameters: file.ReadAllText().</item>
/// <item>Directory.EnumerateFiles(directory) and the other Directory methods matched the same way:
/// directory.EnumerateFiles(). Directory.GetFiles returns string[] where
/// ProjectDirectory.GetFiles returns IEnumerable&lt;string&gt;, so it is not matched.</item>
/// <item>Path.GetFullPath(path): path.FullPath.</item>
/// <item>new FileInfo(file) and new DirectoryInfo(directory): .Info.</item>
/// </list>
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class InstanceMemberAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The diagnostic property holding the name of the member to use.
    /// </summary>
    public const string MemberKey = "Member";

    /// <summary>
    /// The diagnostic property that is "true" when the member is a property.
    /// </summary>
    public const string IsPropertyKey = "IsProperty";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.PROJFILES010];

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

            // The names worth binding: the methods of ProjectFile and ProjectDirectory, and GetFullPath
            HashSet<string> names =
            [
                with(StringComparer.Ordinal),
                "GetFullPath"
            ];
            AddMethodNames(names, symbols.ProjectFile);
            AddMethodNames(names, symbols.ProjectDirectory);

            start.RegisterSyntaxNodeAction(
                _ => AnalyzeInvocation(_, symbols, names),
                SyntaxKind.InvocationExpression);
            start.RegisterSyntaxNodeAction(
                _ => AnalyzeCreation(_, symbols),
                SyntaxKind.ObjectCreationExpression,
                SyntaxKind.ImplicitObjectCreationExpression);
        });
    }

    static void AddMethodNames(HashSet<string> names, INamedTypeSymbol type)
    {
        // Overrides are left out: ToString would otherwise bind every x.ToString("N2"), and no File
        // or Directory method shares a name with one
        foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
        {
            if (method is {MethodKind: MethodKind.Ordinary, IsStatic: false, IsOverride: false})
            {
                names.Add(method.Name);
            }
        }
    }

    static void AnalyzeInvocation(SyntaxNodeAnalysisContext context, ProjectFilesSymbols symbols, HashSet<string> names)
    {
        var invocation = (InvocationExpressionSyntax) context.Node;
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count == 0 ||
            invocation.Expression is not (MemberAccessExpressionSyntax or IdentifierNameSyntax) ||
            !names.Contains(MethodName(invocation.Expression)))
        {
            return;
        }

        // Named arguments can be in any order, and the member's parameter names differ
        if (arguments.Any(_ => _.NameColon != null))
        {
            return;
        }

        var semanticModel = context.SemanticModel;
        var cancel = context.CancellationToken;
        if (semanticModel.GetSymbolInfo(invocation, cancel).Symbol is not IMethodSymbol {IsStatic: true} method ||
            method.Parameters.IsEmpty ||
            method.Parameters[0].Type.SpecialType != SpecialType.System_String)
        {
            return;
        }

        var receiver = arguments[0].Expression;
        var type = semanticModel.GetTypeInfo(receiver, cancel).Type;
        if (type == null)
        {
            return;
        }

        var template = Template(type, symbols);
        if (template == null)
        {
            return;
        }

        if (method.Name == "GetFullPath")
        {
            if (ProjectFilesSymbols.IsSystemIO(method, "Path") &&
                method.Parameters.Length == 1)
            {
                Report(context, invocation, receiver, type, template, "FullPath", true, "Path.GetFullPath");
            }

            return;
        }

        var containingType = SymbolEqualityComparer.Default.Equals(template, symbols.ProjectFile) ? "File" : "Directory";
        if (!ProjectFilesSymbols.IsSystemIO(method, containingType) ||
            !HasMatchingMethod(template, method, arguments.Count - 1))
        {
            return;
        }

        Report(context, invocation, receiver, type, template, method.Name, false, $"{containingType}.{method.Name}");
    }

    static void AnalyzeCreation(SyntaxNodeAnalysisContext context, ProjectFilesSymbols symbols)
    {
        var creation = (BaseObjectCreationExpressionSyntax) context.Node;
        if (creation is not {ArgumentList.Arguments.Count: 1, Initializer: null} ||
            creation.ArgumentList.Arguments[0].NameColon != null)
        {
            return;
        }

        // new FileInfo(file) is checked on the syntax first. new(file) has no type to check.
        if (creation is ObjectCreationExpressionSyntax {Type: var typeSyntax} &&
            TypeName(typeSyntax) is not ("FileInfo" or "DirectoryInfo"))
        {
            return;
        }

        var semanticModel = context.SemanticModel;
        var cancel = context.CancellationToken;
        if (semanticModel.GetSymbolInfo(creation, cancel).Symbol is not IMethodSymbol {MethodKind: MethodKind.Constructor} constructor)
        {
            return;
        }

        var receiver = creation.ArgumentList.Arguments[0].Expression;
        var type = semanticModel.GetTypeInfo(receiver, cancel).Type;
        if (type == null)
        {
            return;
        }

        if (ProjectFilesSymbols.IsSystemIO(constructor, "FileInfo") &&
            symbols.IsFile(type))
        {
            Report(context, creation, receiver, type, symbols.ProjectFile, "Info", true, "new FileInfo");
            return;
        }

        if (ProjectFilesSymbols.IsSystemIO(constructor, "DirectoryInfo") &&
            symbols.IsDirectory(type))
        {
            Report(context, creation, receiver, type, symbols.ProjectDirectory, "Info", true, "new DirectoryInfo");
        }
    }

    static INamedTypeSymbol? Template(ITypeSymbol type, ProjectFilesSymbols symbols)
    {
        if (symbols.IsFile(type))
        {
            return symbols.ProjectFile;
        }

        if (symbols.IsDirectory(type))
        {
            return symbols.ProjectDirectory;
        }

        return null;
    }

    // ProjectFile.ReadAllText(Encoding) matches File.ReadAllText(string, Encoding). The return type
    // must match too, so the replacement has the same type. Every parameter the call leaves out
    // must be optional on the member.
    static bool HasMatchingMethod(INamedTypeSymbol template, IMethodSymbol method, int argumentCount)
    {
        foreach (var candidate in template.GetMembers(method.Name).OfType<IMethodSymbol>())
        {
            if (candidate.IsStatic ||
                candidate.Parameters.Length != method.Parameters.Length - 1 ||
                !SymbolEqualityComparer.Default.Equals(candidate.ReturnType, method.ReturnType))
            {
                continue;
            }

            var matches = true;
            for (var index = 0; index < candidate.Parameters.Length; index++)
            {
                var parameter = candidate.Parameters[index];
                if (!SymbolEqualityComparer.Default.Equals(parameter.Type, method.Parameters[index + 1].Type) ||
                    (index >= argumentCount && !parameter.IsOptional))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return true;
            }
        }

        return false;
    }

    static void Report(SyntaxNodeAnalysisContext context, ExpressionSyntax node, ExpressionSyntax receiver, ITypeSymbol type, INamedTypeSymbol template, string member, bool isProperty, string replaced)
    {
        // A generated directory with a file or subdirectory named like the member hides it
        if (!ProjectFilesSymbols.IsInheritedMember(type, member, template))
        {
            return;
        }

        var properties = ImmutableDictionary<string, string?>.Empty
            .Add(MemberKey, member)
            .Add(IsPropertyKey, isProperty ? "true" : "false");
        context.ReportDiagnostic(
            Diagnostic.Create(
                DiagnosticDescriptors.PROJFILES010,
                node.GetLocation(),
                properties,
                receiver.ToString(),
                member,
                replaced));
    }

    static string MethodName(ExpressionSyntax expression) =>
        expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            _ => ""
        };

    static string TypeName(TypeSyntax type) =>
        type switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            _ => ""
        };
}
