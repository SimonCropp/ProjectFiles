[TestFixture]
public class InstanceMemberAnalyzerTests
{
    [TestCase("string", "File.ReadAllText(file)", "ReadAllText", "File.ReadAllText")]
    [TestCase("string", "File.ReadAllText(file, Encoding.UTF8)", "ReadAllText", "File.ReadAllText")]
    [TestCase("byte[]", "File.ReadAllBytes(file)", "ReadAllBytes", "File.ReadAllBytes")]
    [TestCase("FileStream", "File.OpenRead(file)", "OpenRead", "File.OpenRead")]
    [TestCase("StreamReader", "File.OpenText(file)", "OpenText", "File.OpenText")]
    [TestCase("Task<string>", "File.ReadAllTextAsync(file)", "ReadAllTextAsync", "File.ReadAllTextAsync")]
    [TestCase("Task<string>", "File.ReadAllTextAsync(file, cancel)", "ReadAllTextAsync", "File.ReadAllTextAsync")]
    [TestCase("Task<string>", "File.ReadAllTextAsync(file, Encoding.UTF8, cancel)", "ReadAllTextAsync", "File.ReadAllTextAsync")]
    [TestCase("string", "Path.GetFullPath(file)", "FullPath", "Path.GetFullPath")]
    [TestCase("FileInfo", "new FileInfo(file)", "Info", "new FileInfo")]
    public async Task FileMember(string type, string expression, string member, string replaced)
    {
        var source = $$"""
                       using System.IO;
                       using System.Text;
                       using System.Threading;
                       using System.Threading.Tasks;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           {{type}} Method(ProjectFile file, CancellationToken cancel) =>
                               {{expression}};
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES010"));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo($"Use the {member} member of 'file' instead of {replaced}"));
    }

    [TestCase("IEnumerable<string>", "Directory.EnumerateFiles(directory)", "EnumerateFiles", "Directory.EnumerateFiles")]
    [TestCase("IEnumerable<string>", "Directory.EnumerateDirectories(directory)", "EnumerateDirectories", "Directory.EnumerateDirectories")]
    [TestCase("string", "Path.GetFullPath(directory)", "FullPath", "Path.GetFullPath")]
    [TestCase("DirectoryInfo", "new DirectoryInfo(directory)", "Info", "new DirectoryInfo")]
    public async Task DirectoryMember(string type, string expression, string member, string replaced)
    {
        var source = $$"""
                       using System.Collections.Generic;
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           {{type}} Method(ProjectDirectory directory) =>
                               {{expression}};
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES010"));
        Assert.That(
            diagnostics[0].GetMessage(),
            Is.EqualTo($"Use the {member} member of 'directory' instead of {replaced}"));
    }

    [Test]
    public async Task GeneratedProperty()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText(ProjectFiles.Config.appsettings_json);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES010"));
    }

    [Test]
    public async Task GeneratedDirectory()
    {
        var source = """
                     using System.Collections.Generic;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         IEnumerable<string> Method() =>
                             Directory.EnumerateFiles(ProjectFiles.Config);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES010"));
    }

    [Test]
    public async Task ImplicitObjectCreation()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         FileInfo Method(ProjectFile file) =>
                             new(file);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES010"));
    }

    // Directory.GetFiles returns string[], ProjectDirectory.GetFiles IEnumerable<string>
    [TestCase("Directory.GetFiles(directory)")]
    [TestCase("Directory.GetDirectories(directory)")]
    public async Task DifferentReturnTypeIsNotReported(string expression)
    {
        var source = $$"""
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           string[] Method(ProjectDirectory directory) =>
                               {{expression}};
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [TestCase("Directory.EnumerateFiles(directory, \"*.json\")")]
    [TestCase("Directory.EnumerateDirectories(directory, \"*\")")]
    public async Task NoMatchingOverloadIsNotReported(string expression)
    {
        var source = $$"""
                       using System.Collections.Generic;
                       using System.IO;
                       using ProjectFilesGenerator;

                       class Target
                       {
                           IEnumerable<string> Method(ProjectDirectory directory) =>
                               {{expression}};
                       }
                       """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task FileMethodOnDirectoryIsNotReported()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method(ProjectDirectory directory) =>
                             File.ReadAllText(directory);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task StringArgumentIsNotReported()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         string Method(string path) =>
                             File.ReadAllText(path);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task NamedArgumentIsNotReported()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method(ProjectFile file) =>
                             File.ReadAllText(path: file);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    // Docs has a subdirectory named Info, so Docs.Info is that directory, not the DirectoryInfo
    [Test]
    public async Task HiddenMemberIsNotReported()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         DirectoryInfo Method() =>
                             new DirectoryInfo(ProjectFiles.Docs);
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task ObjectInitializerIsNotReported()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         FileInfo Method(ProjectFile file) =>
                             new FileInfo(file)
                             {
                                 IsReadOnly = true
                             };
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Is.Empty);
    }
}
