[TestFixture]
public class StringLiteralPathCodeFixProviderTests
{
    [Test]
    public async Task FilePath()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText("Config/appsettings.json");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task NestedDirectory()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         bool Method() =>
                             Directory.Exists("Config/Dev");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task PathCombineArgument()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(AppContext.BaseDirectory, "fileAtRoot.txt");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task Constructor()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         FileInfo Method() =>
                             new FileInfo("Config/appsettings.json");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task NoUsing()
    {
        var source = """
                     using System.IO;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText("Config/appsettings.json");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task InsideNamespace()
    {
        var source = """
                     namespace ProjectFilesGenerator.Consumer;

                     using System.IO;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText("fileAtRoot.txt");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task NameHiddenByLocalType()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class ProjectFiles;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText("fileAtRoot.txt");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }
}
