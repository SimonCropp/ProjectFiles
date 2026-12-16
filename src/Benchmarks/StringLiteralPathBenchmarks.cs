using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using ProjectFiles.Analyzers;

// What StringLiteralPathAnalyzer costs on top of the compiler, on a fresh compilation as every
// edit makes. The analyzer maps every generated path the first time a literal is passed to a
// call, so the cost to watch is how that grows with the number of copied files.
[MemoryDiagnoser]
public class StringLiteralPathBenchmarks
{
    [Params(100, 1000, 10000)]
    public int FileCount { get; set; }

    CSharpCompilation compilation = null!;
    SyntaxTree document = null!;
    ImmutableArray<DiagnosticAnalyzer> analyzers = [new StringLiteralPathAnalyzer()];
    ImmutableArray<DiagnosticAnalyzer> noOp = [new NoOpAnalyzer()];

    [GlobalSetup]
    public void Setup()
    {
        var manifest = new StringBuilder();
        for (var index = 0; index < FileCount; index++)
        {
            manifest.AppendLine($"File|Fixtures/group-{index % 50}/Sub_{index % 7}/Sample{index}.verified.txt");
        }

        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var trees = Enumerable
            .Range(0, 20)
            .Select(_ => CSharpSyntaxTree.ParseText(UserSource(_), parseOptions, $"User{_}.cs"))
            .ToArray();
        document = trees[0];

        var runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var references = ((string) AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(_ => Path.GetDirectoryName(_) == runtimeDirectory)
            .Select(MetadataReference (_) => MetadataReference.CreateFromFile(_))
            .ToArray();
        var source = CSharpCompilation.Create(
            "Benchmark",
            trees,
            references,
            new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        CSharpGeneratorDriver
            .Create([new Generator().AsSourceGenerator()], [new Text("obj/ProjectFiles.manifest.txt", manifest.ToString())], parseOptions)
            .RunGeneratorsAndUpdateCompilation(source, out var output, out _);
        compilation = (CSharpCompilation) output;

        var errors = compilation.GetDiagnostics().Count(_ => _.Severity == DiagnosticSeverity.Error);
        if (errors > 0)
        {
            throw new($"{errors} compile errors");
        }

        // The one generated path in the document
        if (AnalyzeDocument() != 1)
        {
            throw new("Expected one diagnostic");
        }
    }

    // Literals passed to calls, as most code has, and one generated path
    static string UserSource(int index) =>
        $$"""
          using System;
          using System.IO;

          public class User{{index}}
          {
              public string Describe(int value)
              {
                  Console.WriteLine("Describing {0}", value);
                  var text = string.Format("{0} items", value);
                  if (File.Exists("settings.local.json"))
                  {
                      text = string.Concat(text, " with settings");
                  }

                  return text.Replace("items", "entries");
              }

              public string Read() =>
                  File.ReadAllText("Fixtures/group-{{index}}/Sub_{{index % 7}}/Sample{{index}}.verified.txt");
          }
          """;

    // The edited document as the IDE binds it, without the analyzer
    [Benchmark(Baseline = true)]
    public int BindDocument() =>
        compilation
            .Clone()
            .GetSemanticModel(document)
            .GetDiagnostics()
            .Length;

    // The edited document with the analyzer, as the IDE analyzes it after an edit
    [Benchmark]
    public int AnalyzeDocument() =>
        Analyze(analyzers);

    // What running any analyzer over the document costs, to take out of AnalyzeDocument
    [Benchmark]
    public int AnalyzeDocumentNoOp() =>
        Analyze(noOp);

    int Analyze(ImmutableArray<DiagnosticAnalyzer> analyzers)
    {
        var withAnalyzers = compilation
            .Clone()
            .WithAnalyzers(analyzers);
        return withAnalyzers
            .GetAnalyzerSemanticDiagnosticsAsync(withAnalyzers.Compilation.GetSemanticModel(document), null, CancellationToken.None)
            .GetAwaiter()
            .GetResult()
            .Length;
    }

    // A build binds everything anyway
    [Benchmark]
    public int Build() =>
        compilation
            .Clone()
            .GetDiagnostics()
            .Length;

    [Benchmark]
    public int BuildWithAnalyzer() =>
        compilation
            .Clone()
            .WithAnalyzers(analyzers)
            .GetAllDiagnosticsAsync()
            .GetAwaiter()
            .GetResult()
            .Length;

    [Benchmark]
    public int BuildWithNoOp() =>
        compilation
            .Clone()
            .WithAnalyzers(noOp)
            .GetAllDiagnosticsAsync()
            .GetAwaiter()
            .GetResult()
            .Length;

    // Registers what StringLiteralPathAnalyzer does and does nothing with it. A benchmark is no
    // analyzer project, so the rule for one does not apply.
#pragma warning disable RS1036
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    class NoOpAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
            [new("NOOP", "NoOp", "NoOp", "NoOp", DiagnosticSeverity.Warning, true)];

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start =>
                start.RegisterSyntaxNodeAction(Ignore, SyntaxKind.StringLiteralExpression));
        }

        static void Ignore(SyntaxNodeAnalysisContext context)
        {
        }
    }
#pragma warning restore RS1036

    class Text(string path, string content) : AdditionalText
    {
        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancel = default) =>
            SourceText.From(content, Encoding.UTF8);
    }
}
