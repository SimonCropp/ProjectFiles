/// <summary>
/// Builds a project holding the test source and the code the ProjectFiles generator emits for it,
/// then runs the analyzer and code fix over it.
/// </summary>
static class TestProject
{
    static CSharpParseOptions parseOptions = new(LanguageVersion.Preview);

    static CSharpCompilationOptions compilationOptions = new(
        OutputKind.DynamicallyLinkedLibrary,
        nullableContextOptions: NullableContextOptions.Enable);

    static AdhocWorkspace workspace = new();

    static CodeFixProvider[] codeFixProviders =
    [
        new PathCombineCodeFixProvider(),
        new PathCombineAddOperatorCodeFixProvider()
    ];

    // Only the framework assemblies. The generator assembly declares a ProjectFiles namespace,
    // which would hide the generated ProjectFiles class from the test source.
    static MetadataReference[] references = GetReferences();

    static (string name, string source)[] generated = RunGenerator();

    static MetadataReference[] GetReferences()
    {
        var runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var trustedAssemblies = (string) AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
        return trustedAssemblies
            .Split(Path.PathSeparator)
            .Where(_ => Path.GetDirectoryName(_) == runtimeDirectory)
            .Select(MetadataReference (_) => MetadataReference.CreateFromFile(_))
            .ToArray();
    }

    static (string name, string source)[] RunGenerator()
    {
        // The manifest ProjectFiles.props writes. GitRepoDirectory is only emitted for a project
        // file that exists inside a git repository, so this test assembly stands in for it.
        var projectFile = typeof(TestProject).Assembly.Location.Replace('\\', '/');
        var manifest = new ManifestText(
            $"""
             Project|{projectFile}
             Solution|{Path.GetDirectoryName(projectFile)!.Replace('\\', '/')}/Target.slnx
             File|Config/appsettings.json
             """);

        var compilation = CSharpCompilation.Create(
            "Target",
            references: references,
            options: compilationOptions);

        var driver = CSharpGeneratorDriver
            .Create(
                [new ProjectFiles.Generator().AsSourceGenerator()],
                [manifest],
                parseOptions)
            .RunGenerators(compilation);

        return driver
            .GetRunResult()
            .GeneratedTrees
            .Select(_ => (Path.GetFileName(_.FilePath), _.ToString()))
            .ToArray();
    }

    public static Document CreateDocument(string source)
    {
        var project = workspace.CurrentSolution
            .AddProject("Target", "Target", LanguageNames.CSharp)
            .WithParseOptions(parseOptions)
            .WithCompilationOptions(compilationOptions)
            .AddMetadataReferences(references);

        foreach (var (name, generatedSource) in generated)
        {
            project = project
                .AddDocument(name, generatedSource)
                .Project;
        }

        return project.AddDocument("Target.cs", source);
    }

    public static Task<Diagnostic[]> GetDiagnostics(string source) =>
        GetDiagnostics(CreateDocument(source));

    static async Task<Diagnostic[]> GetDiagnostics(Document document)
    {
        var compilation = await GetCompilation(document);
        var diagnostics = await compilation
            .WithAnalyzers([new PathCombineAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();
        return diagnostics.ToArray();
    }

    // Applies the code fix for the single diagnostic in the source, and returns the fixed source
    public static async Task<string> ApplyCodeFix(string source)
    {
        var document = CreateDocument(source);
        var diagnostics = await GetDiagnostics(document);
        if (diagnostics.Length != 1)
        {
            throw new($"Expected one diagnostic. Found:{Environment.NewLine}{string.Join(Environment.NewLine, diagnostics)}");
        }

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostics[0],
            (action, _) => actions.Add(action),
            Cancel.None);
        var provider = codeFixProviders.Single(_ => _.FixableDiagnosticIds.Contains(diagnostics[0].Id));
        await provider.RegisterCodeFixesAsync(context);

        var operations = await actions.Single().GetOperationsAsync(Cancel.None);
        var operation = operations.OfType<ApplyChangesOperation>().Single();
        var fixedDocument = operation.ChangedSolution.GetDocument(document.Id)!;

        // the fix must leave code that still compiles
        await GetCompilation(fixedDocument);

        var text = await fixedDocument.GetTextAsync();
        return text.ToString();
    }

    static async Task<Compilation> GetCompilation(Document document)
    {
        var compilation = (await document.Project.GetCompilationAsync())!;
        var errors = compilation
            .GetDiagnostics()
            .Where(_ => _.Severity == DiagnosticSeverity.Error)
            .ToArray();
        if (errors.Length > 0)
        {
            throw new($"Compilation errors:{Environment.NewLine}{string.Join(Environment.NewLine, errors.Select(_ => _.ToString()))}");
        }

        return compilation;
    }

    class ManifestText(string text) :
        AdditionalText
    {
        public override string Path => "obj/ProjectFiles.manifest.txt";

        public override SourceText GetText(Cancel cancel = default) =>
            SourceText.From(text, Encoding.UTF8);
    }
}
