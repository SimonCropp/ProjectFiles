[TestFixture]
public class FullyQualifiedJoinAnalyzerTests
{
    [TestCase("ProjectDirectory")]
    [TestCase("ProjectFile")]
    [TestCase("SolutionDirectory")]
    [TestCase("SolutionFile")]
    [TestCase("GitRepoDirectory")]
    public async Task PathJoin(string property)
    {
        var source = $$"""
                       using System;
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           string Method() =>
                               Path.Join(AppContext.BaseDirectory, ProjectFiles.{{property}});
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES008"));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo($"'ProjectFiles.{property}' is a fully qualified path, so joining it after other parts gives a broken path"));
    }

    [Test]
    public async Task PathJoinFirstArgumentIsNotReported()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Join(ProjectFiles.ProjectDirectory, "Settings");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task PathJoinCopiedFileIsNotReported()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Join(AppContext.BaseDirectory, ProjectFiles.fileAtRoot_txt);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task OtherJoinIsNotReported()
    {
        var source = """
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             string.Join(",", "a", ProjectFiles.ProjectDirectory);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task StringPlusDirectory()
    {
        var source = """
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method(string prefix) =>
                             prefix + ProjectFiles.ProjectDirectory;
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES008"));
    }

    // The name is checked before binding, so these spellings of the same property have to get past it
    [TestCase("ProjectDirectory")]
    [TestCase("(ProjectDirectory)")]
    [TestCase("ProjectDirectory!")]
    [TestCase("global::ProjectFilesGenerator.ProjectFiles.ProjectDirectory")]
    public async Task StringPlusDirectorySpelledOtherwise(string right)
    {
        var source = $$"""
                       using static ProjectFilesGenerator.ProjectFiles;

                       class Target
                       {
                           string Method(string prefix) =>
                               prefix + {{right}};
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES008"));
    }

    [Test]
    public async Task StringPlusFile()
    {
        var source = """
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method(string prefix) =>
                             prefix + ProjectFiles.ProjectFile;
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES008"));
    }

    [Test]
    public async Task DirectoryPlusDirectory()
    {
        var source = """
                     using ProjectFilesGenerator;

                     class Target
                     {
                         ProjectDirectory Method() =>
                             ProjectFiles.Config + ProjectFiles.SolutionDirectory;
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES008"));
    }

    [Test]
    public async Task FullyQualifiedOnTheLeftIsNotReported()
    {
        var source = """
                     using ProjectFilesGenerator;

                     class Target
                     {
                         ProjectDirectory Method() =>
                             ProjectFiles.ProjectDirectory + "Settings";
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task CopiedFileOnTheRightIsNotReported()
    {
        var source = """
                     using ProjectFilesGenerator;

                     class Target
                     {
                         ProjectFile Method() =>
                             ProjectFiles.ProjectDirectory + ProjectFiles.fileAtRoot_txt;
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task PathPropertyIsStringConcatenation()
    {
        var source = """
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             "Project: " + ProjectFiles.ProjectDirectory.Path;
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }
}
