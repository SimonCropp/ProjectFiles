[TestFixture]
public class PathCombineAddOperatorAnalyzerTests
{
    [TestCase("ProjectFiles.ProjectDirectory")]
    [TestCase("ProjectFiles.GitRepoDirectory")]
    // a generated directory, whose type derives from ProjectDirectory
    [TestCase("ProjectFiles.Config")]
    public async Task DirectoryAndString(string directory)
    {
        var source = $$"""
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           string Method() =>
                               Path.Combine({{directory}}, "nested");
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES007"));
        Assert.That(diagnostics[0].Severity, Is.EqualTo(DiagnosticSeverity.Info));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo($"'{directory}' is a ProjectDirectory, so it can be combined with the + operator instead of Path.Combine"));
    }

    [Test]
    public async Task DirectoryAndStrings()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.Config, "a", "b", "c", "d", "e");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES007"));
    }

    [Test]
    public async Task DirectoryVariableAndStringVariable()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method(ProjectDirectory directory, string name) =>
                             Path.Combine(directory, name);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES007"));
    }

    [TestCase("/rooted")]
    [TestCase(@"\rooted")]
    [TestCase(@"\\server\share")]
    [TestCase("C:/rooted")]
    public async Task RootedStringIsNotReported(string path)
    {
        // Path.Combine discards the directory before a rooted path, but + would append it
        var source = $$"""
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           string Method() =>
                               Path.Combine(ProjectFiles.Config, "nested", @"{{path}}");
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task DirectoryAndFileArguments()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.ProjectDirectory, ProjectFiles.Config, "Dev", ProjectFiles.fileAtRoot_txt);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES007"));
    }

    [Test]
    public async Task FileNotLastIsNotReported()
    {
        // nothing joins onto a ProjectFile, so ProjectFile + "backup" would concatenate
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.ProjectDirectory, ProjectFiles.fileAtRoot_txt, "backup");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task StringFirstIsNotReported()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.ProjectDirectory.Path, "nested");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task FullyQualifiedArgumentReportsOnlyThat()
    {
        // ProjectFiles.SolutionDirectory.Path is a string, but Path.Combine discards the directory
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.Config, ProjectFiles.SolutionDirectory.Path);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES006"));
    }
}
