[TestFixture]
public class FullyQualifiedJoinCodeFixProviderTests
{
    [Test]
    public async Task PathJoinLastArgument()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Join(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory);
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task PathJoinFollowedByOtherArguments()
    {
        var source = """
                     using System;
                     using System.IO;
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             Path.Join(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory, "Settings");
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source));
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

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task StringPlusDirectoryConcatenateAsText()
    {
        var source = """
                     using ProjectFilesGenerator;

                     class Target
                     {
                         string Method() =>
                             "Project: " + ProjectFiles.ProjectDirectory;
                     }
                     """;

        await Verify(await TestProject.ApplyCodeFix(source, action: 1));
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

        await Verify(await TestProject.ApplyCodeFix(source));
    }

    [Test]
    public async Task ConcatenateActionOnlyForStringLeft()
    {
        var stringLeft = """
                         using ProjectFilesGenerator;

                         class Target
                         {
                             string Method(string prefix) =>
                                 prefix + ProjectFiles.ProjectDirectory;
                         }
                         """;
        Assert.That(
            await TestProject.GetCodeFixTitles(stringLeft),
            Is.EqualTo(new[]
            {
                "Remove what is joined before the fully qualified path",
                "Concatenate as text"
            }));

        var directoryLeft = """
                            using ProjectFilesGenerator;

                            class Target
                            {
                                ProjectDirectory Method() =>
                                    ProjectFiles.Config + ProjectFiles.SolutionDirectory;
                            }
                            """;

        Assert.That(
            await TestProject.GetCodeFixTitles(directoryLeft),
            Is.EqualTo(new[]
            {
                "Remove what is joined before the fully qualified path"
            }));
    }
}
