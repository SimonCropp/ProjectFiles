[TestFixture]
public class PathCombineCodeFixProviderTests
{
    [Test]
    public async Task ConvertedToString()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         bool Method() =>
                             File.Exists(Path.Combine(AppContext.BaseDirectory, ProjectFiles.ProjectFile));
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task AssignedToString()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         void Method()
                         {
                             string path = Path.Combine(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory);
                         }
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task AssignedToVarUsedAsString()
    {
        // every use of path converts it to string, so path can be a ProjectDirectory
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         bool Method()
                         {
                             var path = Path.Combine(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory);
                             return Directory.Exists(path);
                         }
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task AssignedToVar()
    {
        // the bare property would make path a ProjectDirectory, so .Path keeps it a string
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         int Method()
                         {
                             var path = Path.Combine(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory);
                             return path.Length;
                         }
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task MemberAccessOnResult()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         int Method() =>
                             Path.Combine(AppContext.BaseDirectory, ProjectFiles.GitRepoDirectory).Length;
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task FullPath()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         void Method()
                         {
                             var path = Path.Combine(AppContext.BaseDirectory, ProjectFiles.SolutionFile.FullPath);
                         }
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task FollowedByOtherArguments()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(AppContext.BaseDirectory, "Sub", ProjectFiles.ProjectDirectory, "Settings", "app.json");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task MultilineFollowedByOtherArguments()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Combine(
                                 AppContext.BaseDirectory,
                                 ProjectFiles.ProjectDirectory,
                                 "Settings",
                                 "app.json");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task MultilineConvertedToString()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         bool Method() =>
                             File.Exists(
                                 Path.Combine(
                                     AppContext.BaseDirectory,
                                     ProjectFiles.ProjectFile));
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }
}
