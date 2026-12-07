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

    [Test]
    public async Task PathCombineArgument()
    {
        var source = """
                     using System;
                     using System.IO;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(AppContext.BaseDirectory, "fileAtRoot.txt");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES009"));
    }

    [Test]
    public async Task ExpandedParamsArgument()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         string Method(string a, string b, string c, string d) =>
                             Path.Combine(a, b, c, d, "fileAtRoot.txt");
                     }
                     """;

        var diagnostics = await TestProject.GetDiagnostics(source);
        Assert.That(diagnostics, Has.Length.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo("PROJFILES009"));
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
}
