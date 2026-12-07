[TestFixture]
public class InstanceMemberCodeFixProviderTests
{
    [Test]
    public async Task FileMethod()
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

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task MethodWithArguments()
    {
        var source = """
                     using System.IO;
                     using System.Text;
                     using System.Threading;
                     using System.Threading.Tasks;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         Task<string> Method(CancellationToken cancel) =>
                             File.ReadAllTextAsync(ProjectFiles.Config.appsettings_json, Encoding.UTF8, cancel);
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task MultilineArguments()
    {
        var source = """
                     using System.IO;
                     using System.Text;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             File.ReadAllText(
                                 ProjectFiles.Config.appsettings_json,
                                 Encoding.UTF8);
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task DirectoryMethod()
    {
        var source = """
                     using System.Collections.Generic;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         IEnumerable<string> Method() =>
                             Directory.EnumerateFiles(ProjectFiles.Config.Dev);
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task GetFullPath()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.GetFullPath(ProjectFiles.Config);
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task NewFileInfo()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         long Method() =>
                             new FileInfo(ProjectFiles.fileAtRoot_txt).Length;
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task ImplicitObjectCreation()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         DirectoryInfo Method(ProjectDirectory directory) =>
                             new(directory);
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task ReceiverNeedsParentheses()
    {
        var source = """
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method(ProjectFile? file) =>
                             File.ReadAllText(file ?? ProjectFiles.fileAtRoot_txt);
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }
}
