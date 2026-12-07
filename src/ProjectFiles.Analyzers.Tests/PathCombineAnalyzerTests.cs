[TestFixture]
public class PathCombineAnalyzerTests
{
    [TestCase("ProjectDirectory")]
    [TestCase("ProjectFile")]
    [TestCase("SolutionDirectory")]
    [TestCase("SolutionFile")]
    [TestCase("GitRepoDirectory")]
    public async Task FullyQualifiedProperty(string property)
    {
        var source = $$"""
                       using System;
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           string Method() =>
                               Path.Combine(AppContext.BaseDirectory, ProjectFiles.{{property}});
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES006"));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo($"'ProjectFiles.{property}' is a fully qualified path, so Path.Combine discards the arguments before it"));
    }

    [TestCase("Path")]
    [TestCase("FullPath")]
    public async Task PathOfFullyQualifiedProperty(string member)
    {
        var source = $$"""
                       using System;
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           string Method() =>
                               Path.Combine(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory.{{member}});
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES006"));
    }

    [Test]
    public async Task FullyQualifiedPropertyFollowedByOtherArguments()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory, "Settings", "app.json");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES006"));
    }

    [Test]
    public async Task ParamsOverload()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine("a", "b", "c", "d", ProjectFiles.SolutionDirectory, "e");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES006"));
    }

    [Test]
    public async Task MultipleFullyQualifiedPropertiesReportedOnce()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.SolutionDirectory, ProjectFiles.ProjectDirectory, ProjectFiles.ProjectFile);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].GetMessage(), Does.StartWith("'ProjectFiles.ProjectFile'"));
    }

    [Test]
    public async Task UsingStaticPath()
    {
        var source = """
                     using System;
                     using ProjectFilesGenerator;
                     using static System.IO.Path;

                     class Target
                     {
                         string Method() =>
                             Combine(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES006"));
    }

    [Test]
    public async Task FullyQualifiedPropertyFirstIsNotReported()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.ProjectDirectory, "Settings", "app.json");
                     }
                     """;

        // only the suggestion to use the + operator
        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES007"));
    }

    [Test]
    public async Task CopiedFileIsNotReported()
    {
        // copied files are relative to the output directory, so combining them is meaningful
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(AppContext.BaseDirectory, ProjectFiles.Config.appsettings_json);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task OtherCombineIsNotReported()
    {
        var source = """
                     using System;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         static string Combine(string first, string second) =>
                             first + second;

                         string Method() =>
                             Combine(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task NamedArgumentsAreNotReported()
    {
        // named arguments can be reordered, so the position of a discarded argument is not known
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(path2: ProjectFiles.ProjectDirectory, path1: AppContext.BaseDirectory);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }
}
