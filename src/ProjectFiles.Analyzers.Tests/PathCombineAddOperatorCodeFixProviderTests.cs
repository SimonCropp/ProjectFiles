[TestFixture]
public class PathCombineAddOperatorCodeFixProviderTests
{
    [Test]
    public async Task ConvertedToString()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         bool Method() =>
                             Directory.Exists(Path.Combine(ProjectFiles.ProjectDirectory, "nested"));
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task ReturnedAsString()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.Config, "nested", "file.txt");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task VarUsedAsString()
    {
        // every use of path converts it to string, so path can be a ProjectDirectory
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         bool Method()
                         {
                             var path = Path.Combine(ProjectFiles.Config, "nested");
                             return Directory.Exists(path);
                         }
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task VarUsedAsOtherType()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         int Method()
                         {
                             var path = Path.Combine(ProjectFiles.Config, "nested");
                             return path.Length;
                         }
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task ResultConcatenated()
    {
        // ProjectDirectory + ".txt" would join the paths, so the result stays a string
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(ProjectFiles.Config, "nested") + ".txt";
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task ConcatenatedArgument()
    {
        // name + ".json" is parenthesized, so it is not joined as two paths
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method(string name) =>
                             Path.Combine(ProjectFiles.Config, name + ".json");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task Cast()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         object Method() =>
                             (string) Path.Combine(ProjectFiles.Config, "nested");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task Multiline()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         bool Method() =>
                             File.Exists(
                                 Path.Combine(
                                     ProjectFiles.ProjectDirectory,
                                     "Settings",
                                     "app.json"));
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task DirectoryAndFileArguments()
    {
        // ProjectDirectory + ProjectFile gives a ProjectFile
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         bool Method() =>
                             File.Exists(Path.Combine(ProjectFiles.ProjectDirectory, ProjectFiles.Config.appsettings_json));
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }
}
