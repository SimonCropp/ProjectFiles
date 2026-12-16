[TestFixture]
public class StringLiteralPathAnalyzerTests
{
    [TestCase("Config/appsettings.json", "ProjectFiles.Config.appsettings_json")]
    [TestCase("Config/Dev/appsettings.dev.json", "ProjectFiles.Config.Dev.appsettings_dev_json")]
    [TestCase("fileAtRoot.txt", "ProjectFiles.fileAtRoot_txt")]
    [TestCase(@"Config\\appsettings.json", "ProjectFiles.Config.appsettings_json")]
    [TestCase("./Config/appsettings.json", "ProjectFiles.Config.appsettings_json")]
    public async Task FilePath(string path, string member)
    {
        var source = $$"""
                       using System.IO;

                       class Target
                       {
                           string Method() =>
                               File.ReadAllText("{{path}}");
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES009"));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo($"'{path.Replace(@"\\", @"\")}' is generated as {member}"));
    }

    [TestCase("Config", "ProjectFiles.Config")]
    [TestCase("Config/", "ProjectFiles.Config")]
    [TestCase("Config/Dev", "ProjectFiles.Config.Dev")]
    public async Task DirectoryPath(string path, string member)
    {
        var source = $$"""
                       using System.IO;

                       class Target
                       {
                           bool Method() =>
                               Directory.Exists("{{path}}");
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES009"));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo($"'{path}' is generated as {member}"));
    }

    [Test]
    public async Task VerbatimString()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText(@"Config\appsettings.json");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES009"));
    }

    // The first segment, or one that follows the output or project directory, which the copied
    // files mirror
    [TestCase("""Path.Combine("fileAtRoot.txt", directory)""")]
    [TestCase("""Path.Combine(AppContext.BaseDirectory, "fileAtRoot.txt")""")]
    [TestCase("""Path.Join(AppContext.BaseDirectory, "fileAtRoot.txt")""")]
    [TestCase("""Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fileAtRoot.txt")""")]
    [TestCase("""Path.Combine(ProjectFiles.ProjectDirectory, "fileAtRoot.txt")""")]
    [TestCase("""Path.Combine(ProjectFiles.ProjectDirectory.Path, "fileAtRoot.txt")""")]
    [TestCase("""Path.Combine(directory, AppContext.BaseDirectory, "fileAtRoot.txt")""")]
    [TestCase("""Path.Combine(path2: "fileAtRoot.txt", path1: AppContext.BaseDirectory)""")]
    // the expanded form of params
    [TestCase("""Path.Combine(directory, directory, directory, AppContext.BaseDirectory, "fileAtRoot.txt")""")]
    [TestCase("""Path.GetFullPath("fileAtRoot.txt", AppContext.BaseDirectory)""")]
    public async Task PathSegment(string expression)
    {
        var source = $$"""
                       using System;
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           string Method(string directory) =>
                               {{expression}};
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        var reported = diagnostics
            .Where(_ => _.Id == "PROJFILES009")
            .ToArray();
        Assert.That(reported, Has.Length.EqualTo(1));
        Assert.That(
            reported[0].GetMessage(),
            Is.EqualTo("'fileAtRoot.txt' is generated as ProjectFiles.fileAtRoot_txt"));
    }

    // Resolved from another path rather than the directory the copied files are relative to, so
    // the literal names a different file to the generated property
    [TestCase("""Path.Combine(directory, "fileAtRoot.txt")""")]
    [TestCase("""Path.Join(directory, "fileAtRoot.txt")""")]
    [TestCase("""Path.Combine(path2: "fileAtRoot.txt", path1: directory)""")]
    // the expanded form of params
    [TestCase("""Path.Combine(directory, directory, directory, directory, "fileAtRoot.txt")""")]
    [TestCase("""Path.GetFullPath("fileAtRoot.txt", directory)""")]
    [TestCase("""new DirectoryInfo(directory).CreateSubdirectory("Config")""")]
    [TestCase("""File.CreateSymbolicLink(directory, "fileAtRoot.txt")""")]
    [TestCase("""Directory.CreateSymbolicLink(directory, "Config")""")]
    [TestCase("""new FileInfo(directory).CreateAsSymbolicLink("fileAtRoot.txt")""")]
    public async Task PathSegmentResolvedFromOtherPathIsNotReported(string expression)
    {
        var source = $$"""
                       using System.IO;

                       class Target
                       {
                           void Method(string directory) =>
                               {{expression}};
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task SegmentAfterLiteralSegmentIsNotReported()
    {
        // fileAtRoot.txt is resolved from Config, so it is not the root file
        var source = """
                     using System;
                     using System.IO;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(AppContext.BaseDirectory, "Config", "fileAtRoot.txt");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo("'Config' is generated as ProjectFiles.Config"));
    }

    [Test]
    public async Task NamedArgument()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText(path: "Config/appsettings.json");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES009"));
    }

    [Test]
    public async Task Constructor()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         FileInfo Method() =>
                             new FileInfo("Config/appsettings.json");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES009"));
    }

    [Test]
    public async Task UnknownPathIsNotReported()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText("Config/missing.json");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task CaseMismatchIsNotReported()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText("config/appsettings.json");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task NonPathParameterIsNotReported()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         void Method(string path) =>
                             File.WriteAllText(path, "fileAtRoot.txt");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task NonSystemIOMethodIsNotReported()
    {
        var source = """
                     class Target
                     {
                         static string Read(string path) => path;

                         string Method() =>
                             Read("Config/appsettings.json");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task FullyQualifiedPropertyNameIsNotReported()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         bool Method() =>
                             File.Exists("ProjectDirectory");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    // The paths are kept for the generated tree, which an edit to another file keeps, so a file a
    // partial adds after they were read has to be found as well
    [TestCase(
        """
        namespace ProjectFilesGenerator.Types;

        partial class ConfigType
        {
            public ProjectFile extra_json { get; } = new("Config/extra.json");
        }
        """,
        "Config/extra.json",
        "ProjectFiles.Config.extra_json")]
    [TestCase(
        """
        namespace ProjectFilesGenerator;

        static partial class ProjectFiles
        {
            public static ProjectFile extra_txt { get; } = new("extra.txt");
        }
        """,
        "extra.txt",
        "ProjectFiles.extra_txt")]
    public async Task FileAddedByLaterPartial(string partial, string path, string member)
    {
        var document = TestProject.CreateDocument(
            $$"""
              using System.IO;

              class Target
              {
                  string Method() =>
                      File.ReadAllText("{{path}}");
              }
              """);
        Assert.That(await TestProject.GetDiagnostics(document), Is.Empty);

        var withPartial = document.Project
            .AddDocument("Partial.cs", partial)
            .Project
            .GetDocument(document.Id)!;
        var diagnostics = await TestProject.GetDiagnostics(withPartial);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo($"'{path}' is generated as {member}"));
    }
}
