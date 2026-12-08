[TestFixture]
public class GeneratorTest
{
    [Test]
    public Task NoFiles()
    {
        var driver = CSharpGeneratorDriver
            .Create(new Generator())
            .RunGenerators(CreateCompilation());

        return Verify(driver);
    }

    [Test]
    public Task NoFilesWithMetadata()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("file1.txt", "content"),
            CreateAdditionalText("file2.json", "content")
        };

        var options = new MockOptionsProvider([]);

        var driver = CSharpGeneratorDriver
            .Create(new Generator())
            .AddAdditionalTexts(additionalFiles)
            .WithUpdatedAnalyzerConfigOptions(options)
            .RunGenerators(CreateCompilation());

        return Verify(driver);
    }

    [Test]
    public Task SingleFileAtRoot()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("config.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task MultipleFilesAtRoot()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("appsettings.json", "content"),
            CreateAdditionalText("readme.md", "content"),
            CreateAdditionalText("license.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            },
            ["readme.md"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "readme.md"
            },
            ["license.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "license.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task FilesInSingleDirectory()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Config/appsettings.json", "content"),
            CreateAdditionalText("Config/database.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Config/appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/appsettings.json"
            },
            ["Config/database.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/database.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task FilesInNestedDirectories()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Config/appsettings.json", "content"),
            CreateAdditionalText("Config/Dev/appsettings.dev.json", "content"),
            CreateAdditionalText("Config/Prod/appsettings.prod.json", "content"),
            CreateAdditionalText("Data/seed.sql", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Config/appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/appsettings.json"
            },
            ["Config/Dev/appsettings.dev.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/Dev/appsettings.dev.json"
            },
            ["Config/Prod/appsettings.prod.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/Prod/appsettings.prod.json"
            },
            ["Data/seed.sql"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Data/seed.sql"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task MixedRootAndDirectoryFiles()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("readme.md", "content"),
            CreateAdditionalText("Config/appsettings.json", "content"),
            CreateAdditionalText("Scripts/deploy.ps1", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["readme.md"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "readme.md"
            },
            ["Config/appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/appsettings.json"
            },
            ["Scripts/deploy.ps1"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Scripts/deploy.ps1"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task FilesWithSpecialCharacters()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("my-config.json", "content"),
            CreateAdditionalText("app.settings.dev.json", "content"),
            CreateAdditionalText("file_with_underscore.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["my-config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "my-config.json"
            },
            ["app.settings.dev.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "app.settings.dev.json"
            },
            ["file_with_underscore.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "file_with_underscore.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task FilesWithKeywordNames()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("class.json", "content"),
            CreateAdditionalText("namespace.txt", "content"),
            CreateAdditionalText("Config/string.xml", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["class.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "class.json"
            },
            ["namespace.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "namespace.txt"
            },
            ["Config/string.xml"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/string.xml"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task DeepNestedStructure()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Root/Level1/Level2/Level3/deep.txt", "content"),
            CreateAdditionalText("Root/Level1/file1.txt", "content"),
            CreateAdditionalText("Root/file2.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Root/Level1/Level2/Level3/deep.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Root/Level1/Level2/Level3/deep.txt"
            },
            ["Root/Level1/file1.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Root/Level1/file1.txt"
            },
            ["Root/file2.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Root/file2.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task FileExtensionsInPropertyNames()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("config.json", "content"),
            CreateAdditionalText("data.xml", "content"),
            CreateAdditionalText("script.ps1", "content"),
            CreateAdditionalText("readme.md", "content"),
            CreateAdditionalText("file.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config.json"
            },
            ["data.xml"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "data.xml"
            },
            ["script.ps1"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "script.ps1"
            },
            ["readme.md"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "readme.md"
            },
            ["file.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "file.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task PartialMetadataMatch()
    {
        // Some files have metadata, others don't
        var additionalFiles = new[]
        {
            CreateAdditionalText("has-metadata.json", "content"),
            CreateAdditionalText("no-metadata.json", "content"),
            CreateAdditionalText("also-has-metadata.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["has-metadata.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "has-metadata.json"
            },
            ["no-metadata.json"] = [], // Empty metadata
            ["also-has-metadata.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "also-has-metadata.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task AllMsBuildProperties()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("config.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/MyApp.csproj",
            ["build_property.SolutionPath"] = "C:/Projects/MySolution.sln"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task OnlyProjectProperty()
    {
        var additionalFiles = Array.Empty<AdditionalText>();

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Dev/WebApi/WebApi.csproj"
        };

        return Verify(RunGenerator(additionalFiles, [], globalOptions));
    }

    [Test]
    public Task OnlyProjectPropertyUndefined()
    {
        var additionalFiles = Array.Empty<AdditionalText>();

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "*Undefined*"
        };

        return Verify(RunGenerator(additionalFiles, [], globalOptions));
    }

    [Test]
    public Task ProjectPropertyAndSolutionUndefined()
    {
        var additionalFiles = Array.Empty<AdditionalText>();

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Dev/WebApi/WebApi.csproj",
            ["build_property.SolutionPath"] = "*Undefined*"
        };

        return Verify(RunGenerator(additionalFiles, [], globalOptions));
    }

    [Test]
    public Task OnlySolutionProperties()
    {
        var additionalFiles = Array.Empty<AdditionalText>();

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.SolutionPath"] = "C:/Source/MyProduct.sln"
        };

        return Verify(RunGenerator(additionalFiles, [], globalOptions));
    }

    [Test]
    public Task MsBuildPropertiesWithFiles()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("appsettings.json", "content"),
            CreateAdditionalText("Config/database.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            },
            ["Config/database.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/database.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/MyApp.csproj",
            ["build_property.SolutionPath"] = "C:/Projects/MySolution.sln"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task PartialMsBuildProperties()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("readme.md", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["readme.md"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "readme.md"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            // ProjectFile missing
            ["build_property.SolutionPath"] = "C:/Work/Library.sln"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task MSBuildPropertiesWithUnixPaths()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("config.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "/home/user/projects/myapp/myapp.csproj",
            ["build_property.SolutionPath"] = "/home/user/projects/mysolution.sln"
        };

        // On Windows, resolving the driveless unix path prepends the current drive (D: locally, C: on CI).
        // Scrub it so the snapshot is machine independent.
        var settings = new VerifySettings();
        settings.ScrubLinesWithReplace(_ => Regex.Replace(_, "[A-Za-z]:/home/user", "/home/user"));
        return Verify(RunGenerator(additionalFiles, metadata, globalOptions), settings);
    }

    [Test]
    public Task ConflictWithProjectDirectory()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("ProjectDirectory", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["ProjectDirectory"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "ProjectDirectory"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/MyApp.csproj"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ConflictWithProjectFile()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("ProjectFile", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["ProjectFile"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "ProjectFile"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/MyApp.csproj"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ConflictWithSolutionDirectory()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("SolutionDirectory/config.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["SolutionDirectory/config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "SolutionDirectory/config.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.SolutionPath"] = "C:/Source/MyProduct.sln"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task MixedFileAndDirectoryConflicts()
    {
        // Test both file and directory conflicts together
        var additionalFiles = new[]
        {
            // File conflict
            CreateAdditionalText("ProjectFile", "content"),
            // Directory conflict
            CreateAdditionalText("SolutionDirectory/config.json", "content"),
            // Valid file
            CreateAdditionalText("appsettings.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["ProjectFile"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "ProjectFile"
            },
            ["SolutionDirectory/config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "SolutionDirectory/config.json"
            },
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/MyApp.csproj",
            ["build_property.SolutionPath"] = "C:/Source/MyProduct.sln"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ConflictWithSolutionFile()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("SolutionFile", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["SolutionFile"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "SolutionFile"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.SolutionPath"] = "C:/Projects/MySolution.sln"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task MultipleConflicts()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("ProjectDirectory", "content"),
            CreateAdditionalText("SolutionFile", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["ProjectDirectory"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "ProjectDirectory"
            },
            ["SolutionFile"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "SolutionFile"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/foo.csproj",
            ["build_property.SolutionPath"] = "C:/Projects/MySolution.sln"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task NoConflictWhenPropertyNotSet()
    {
        // File named ProjectDirectory is now always reserved, even if MSBuildProjectDirectory isn't set
        // This test should report a conflict
        var additionalFiles = new[]
        {
            CreateAdditionalText("ProjectDirectory", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["ProjectDirectory"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "ProjectDirectory"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task NoConflictInSubdirectory()
    {
        // File named ProjectDirectory in a subdirectory should be fine
        var additionalFiles = new[]
        {
            CreateAdditionalText("Config/ProjectDirectory.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Config/ProjectDirectory.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/ProjectDirectory.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/foo.csproj"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ReservedNamesAreCaseSensitive()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("projectdirectory.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["projectdirectory.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "projectdirectory.txt"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/foo.csproj"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ConflictWithOtherValidFiles()
    {
        // When there's a conflict, the conflicting file should be excluded but other files should still generate
        var additionalFiles = new[]
        {
            CreateAdditionalText("ProjectDirectory", "content"),
            CreateAdditionalText("appsettings.json", "content"),
            CreateAdditionalText("Config/database.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["ProjectDirectory"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "ProjectDirectory"
            },
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            },
            ["Config/database.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/database.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/foo.csproj"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ImplicitUsingsEnabled()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("config.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.ImplicitUsings"] = "enable"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ImplicitUsingsTrue()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("appsettings.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.ImplicitUsings"] = "true"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ImplicitUsingsDisabled()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("config.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.ImplicitUsings"] = "disable"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ImplicitUsingsFalse()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("readme.md", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["readme.md"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "readme.md"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.ImplicitUsings"] = "false"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ImplicitUsingsNotSet()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("data.xml", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["data.xml"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "data.xml"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ImplicitUsingsWithMsBuildProperties()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("appsettings.json", "content"),
            CreateAdditionalText("Config/database.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            },
            ["Config/database.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/database.json"
            }
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/MyApp.csproj",
            ["build_property.SolutionPath"] = "C:/Projects/MySolution.sln",
            ["build_property.ImplicitUsings"] = "enable"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ImplicitUsingsNoFiles()
    {
        var additionalFiles = Array.Empty<AdditionalText>();

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Dev/WebApi/foo.csproj",
            ["build_property.ImplicitUsings"] = "enable"
        };

        return Verify(RunGenerator(additionalFiles, [], globalOptions));
    }

    [Test]
    public Task ContentAtRoot()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("contentAtRoot.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["contentAtRoot.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "contentAtRoot.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentInDirectory()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Data/config.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Data/config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Data/config.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task MixedContentAndNoneItems()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("web.config", "content"),
            CreateAdditionalText("appsettings.json", "content"),
            CreateAdditionalText("Templates/email.html", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["web.config"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "web.config"
            },
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            },
            ["Templates/email.html"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Templates/email.html"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentWithAlwaysCopyToOutput()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("important.dat", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["important.dat"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "important.dat"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task MultipleContentItemsInNestedFolders()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Assets/Images/logo.png", "content"),
            CreateAdditionalText("Assets/Styles/theme.css", "content"),
            CreateAdditionalText("Assets/Scripts/app.js", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Assets/Images/logo.png"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Assets/Images/logo.png"
            },
            ["Assets/Styles/theme.css"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Assets/Styles/theme.css"
            },
            ["Assets/Scripts/app.js"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Assets/Scripts/app.js"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentWithoutCopyToOutputDirectoryShouldBeIgnored()
    {
        // Only files with the metadata are included by MSBuild target
        var additionalFiles = new[]
        {
            CreateAdditionalText("included.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["included.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "included.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentWithVariousExtensions()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("data.xml", "content"),
            CreateAdditionalText("settings.yaml", "content"),
            CreateAdditionalText("readme.md", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["data.xml"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "data.xml"
            },
            ["settings.yaml"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "settings.yaml"
            },
            ["readme.md"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "readme.md"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentItemsGenerateCorrectPropertyNames()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("web.config", "content"),
            CreateAdditionalText("app.settings.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["web.config"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "web.config"
            },
            ["app.settings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "app.settings.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentInMultipleLevelsOfNesting()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Level1/Level2/Level3/deep.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Level1/Level2/Level3/deep.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Level1/Level2/Level3/deep.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentAndNoneInSameDirectory()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Config/web.config", "content"),
            CreateAdditionalText("Config/app.json", "content"),
            CreateAdditionalText("Config/database.xml", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Config/web.config"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/web.config"
            },
            ["Config/app.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/app.json"
            },
            ["Config/database.xml"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/database.xml"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentWithGlobbingPattern()
    {
        // When using globbing in MSBuild (e.g., Content Include="Templates/**/*.html"),
        // MSBuild expands it to individual files
        var additionalFiles = new[]
        {
            CreateAdditionalText("Templates/email.html", "content"),
            CreateAdditionalText("Templates/Invoice/invoice.html", "content"),
            CreateAdditionalText("Templates/Invoice/Styles/invoice.css", "content"),
            CreateAdditionalText("Templates/Receipt/receipt.html", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Templates/email.html"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Templates/email.html"
            },
            ["Templates/Invoice/invoice.html"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Templates/Invoice/invoice.html"
            },
            ["Templates/Invoice/Styles/invoice.css"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Templates/Invoice/Styles/invoice.css"
            },
            ["Templates/Receipt/receipt.html"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Templates/Receipt/receipt.html"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task NestedContentItems()
    {
        // Content items nested within a specific subdirectory structure
        var additionalFiles = new[]
        {
            CreateAdditionalText("wwwroot/assets/images/logo.svg", "content"),
            CreateAdditionalText("wwwroot/assets/images/icons/home.svg", "content"),
            CreateAdditionalText("wwwroot/assets/images/icons/settings.svg", "content"),
            CreateAdditionalText("wwwroot/assets/styles/main.css", "content"),
            CreateAdditionalText("wwwroot/assets/scripts/app.js", "content"),
            CreateAdditionalText("wwwroot/index.html", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["wwwroot/assets/images/logo.svg"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "wwwroot/assets/images/logo.svg"
            },
            ["wwwroot/assets/images/icons/home.svg"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "wwwroot/assets/images/icons/home.svg"
            },
            ["wwwroot/assets/images/icons/settings.svg"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "wwwroot/assets/images/icons/settings.svg"
            },
            ["wwwroot/assets/styles/main.css"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "wwwroot/assets/styles/main.css"
            },
            ["wwwroot/assets/scripts/app.js"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "wwwroot/assets/scripts/app.js"
            },
            ["wwwroot/index.html"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "wwwroot/index.html"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentWithUpdateAttribute()
    {
        // Content items using Update attribute - this only works for files already in @(Content)
        // In web projects, SDK includes files like appsettings*.json in @(Content) by default
        // This test simulates that scenario
        var additionalFiles = new[]
        {
            CreateAdditionalText("appsettings.json", "content"),
            CreateAdditionalText("appsettings.Development.json", "content"),
            CreateAdditionalText("appsettings.Production.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            },
            ["appsettings.Development.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.Development.json"
            },
            ["appsettings.Production.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.Production.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentWithIncludeAttribute()
    {
        // Content items using Include attribute - this adds new files to @(Content)
        var additionalFiles = new[]
        {
            CreateAdditionalText("content.txt", "content"),
            CreateAdditionalText("Templates/email.html", "content"),
            CreateAdditionalText("Data/seed.sql", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["content.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "content.txt"
            },
            ["Templates/email.html"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Templates/email.html"
            },
            ["Data/seed.sql"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Data/seed.sql"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ContentMixedIncludeAndUpdate()
    {
        // Mix of Content Include (new files) and Update (SDK defaults in web projects)
        var additionalFiles = new[]
        {
            CreateAdditionalText("Templates/email.html", "content"), // Include (new file)
            CreateAdditionalText("appsettings.json", "content"), // Update (SDK default in web projects)
            CreateAdditionalText("Data/seed.sql", "content"), // Include (new file)
            CreateAdditionalText("appsettings.Development.json", "content") // Update (SDK default in web projects)
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Templates/email.html"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Templates/email.html"
            },
            ["appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.json"
            },
            ["Data/seed.sql"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Data/seed.sql"
            },
            ["appsettings.Development.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "appsettings.Development.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task NestedDirectoryWithSameName()
    {
        // Directory/Nested/Nested/File.txt - should generate Nested_Level1Type for inner Nested
        var additionalFiles = new[]
        {
            CreateAdditionalText("Directory/Nested/Nested/file.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Directory/Nested/Nested/file.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Directory/Nested/Nested/file.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task MultipleNestedDirectoriesWithSameName()
    {
        // Multiple files with nested directory conflicts - all should be generated with suffixes
        var additionalFiles = new[]
        {
            CreateAdditionalText("Data/Data/config.json", "content"),
            CreateAdditionalText("Config/Config/Config/settings.xml", "content"),
            CreateAdditionalText("Valid/Path/file.txt", "content") // This one doesn't need suffixes
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Data/Data/config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Data/Data/config.json"
            },
            ["Config/Config/Config/settings.xml"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/Config/Config/settings.xml"
            },
            ["Valid/Path/file.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Valid/Path/file.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task NestedDirectoryConflictCaseInsensitive()
    {
        // Should detect conflict even with different casing and apply suffix
        var additionalFiles = new[]
        {
            CreateAdditionalText("Folder/folder/file.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Folder/folder/file.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Folder/folder/file.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task DeeplyNestedWithSameNameAtDifferentLevels()
    {
        // Root/Level1/Level1/Level2/file.txt - conflict at Level1, should get suffix
        var additionalFiles = new[]
        {
            CreateAdditionalText("Root/Level1/Level1/Level2/file.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Root/Level1/Level1/Level2/file.txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Root/Level1/Level1/Level2/file.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task TriplyNestedSameDirectory()
    {
        // Test/Test/Test/file.txt - should generate Test_Level1Type and Test_Level2Type
        var additionalFiles = new[]
        {
            CreateAdditionalText("Test/Test/Test/data.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Test/Test/Test/data.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Test/Test/Test/data.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task LinkedFileFromOtherProject()
    {
        // When a file is linked from another project using the Link metadata,
        // the generator should use the Link path, not the actual file path.
        // Example:
        // <Content Include="..\OtherProject\file in other project.txt">
        //   <Link>file in other project.txt</Link>
        //   <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
        // </Content>
        // The ProjectFilesGenerator metadata will contain "file in other project.txt" (the Link)
        // instead of "..\OtherProject\file in other project.txt" (the actual path)
        var additionalFiles = new[]
        {
            CreateAdditionalText("../OtherProject/file in other project.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["../OtherProject/file in other project.txt"] = new()
            {
                // The Link path is used as the ProjectFilesGenerator metadata
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "file in other project.txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task LinkedFileInSubdirectory()
    {
        // When a linked file should appear in a subdirectory
        // Example:
        // <Content Include="..\SharedAssets\logo.png">
        //   <Link>Assets\Images\logo.png</Link>
        //   <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
        // </Content>
        var additionalFiles = new[]
        {
            CreateAdditionalText("../SharedAssets/logo.png", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["../SharedAssets/logo.png"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Assets/Images/logo.png"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task PF0001_CSharp12Required()
    {
        var compilation = CreateCompilation();

        var driver = CSharpGeneratorDriver
            .Create([new Generator().AsSourceGenerator()],
                parseOptions: CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp11))
            .RunGenerators(compilation);

        return Verify(driver);
    }

    [Test]
    public Task DotFileAtRoot()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText(".txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            [".txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = ".txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task MultipleDotFilesAtRoot()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText(".gitignore", "content"),
            CreateAdditionalText(".env", "content"),
            CreateAdditionalText(".editorconfig", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            [".gitignore"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = ".gitignore"
            },
            [".env"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = ".env"
            },
            [".editorconfig"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = ".editorconfig"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task DotFileInDirectory()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Config/.env", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Config/.env"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/.env"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ConflictBetweenDotFileAndRegularFile()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText(".txt", "content"),
            CreateAdditionalText("_txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            [".txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = ".txt"
            },
            ["_txt"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "_txt"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ConflictBetweenFileWithDotsAndUnderscores()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("config.json", "content"),
            CreateAdditionalText("config_json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config.json"
            },
            ["config_json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config_json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task SameFileNameInDifferentDirectories()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Dir1/config.json", "content"),
            CreateAdditionalText("Dir2/config.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Dir1/config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Dir1/config.json"
            },
            ["Dir2/config.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Dir2/config.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task EmbeddedResourceAtRoot()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("logo.png", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["logo.png"] = EmbeddedMetadata("logo.png", "TestAssembly.logo.png")
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task EmbeddedResourceInDirectory()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Resources/logo.png", "content"),
            CreateAdditionalText("Resources/template.txt", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Resources/logo.png"] = EmbeddedMetadata("Resources/logo.png", "TestAssembly.Resources.logo.png"),
            ["Resources/template.txt"] = EmbeddedMetadata("Resources/template.txt", "TestAssembly.Resources.template.txt")
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task EmbeddedResourceNested()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Resources/Images/Icons/home.svg", "content"),
            CreateAdditionalText("Resources/strings.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Resources/Images/Icons/home.svg"] = EmbeddedMetadata("Resources/Images/Icons/home.svg", "TestAssembly.Resources.Images.Icons.home.svg"),
            ["Resources/strings.json"] = EmbeddedMetadata("Resources/strings.json", "TestAssembly.Resources.strings.json")
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task MixedEmbeddedResourceAndCopyFile()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Resources/logo.png", "content"),
            CreateAdditionalText("Config/appsettings.json", "content"),
            CreateAdditionalText("readme.md", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Resources/logo.png"] = EmbeddedMetadata("Resources/logo.png", "TestAssembly.Resources.logo.png"),
            ["Config/appsettings.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Config/appsettings.json"
            },
            ["readme.md"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "readme.md"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task EmbeddedResourceAndCopyFileSameDirectory()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Assets/logo.png", "content"),
            CreateAdditionalText("Assets/data.json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Assets/logo.png"] = EmbeddedMetadata("Assets/logo.png", "TestAssembly.Assets.logo.png"),
            ["Assets/data.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Assets/data.json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task EmbeddedResourceWithRootNamespace()
    {
        // The manifest name is provided by MSBuild and may differ from the relative path
        var additionalFiles = new[]
        {
            CreateAdditionalText("Resources/logo.png", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Resources/logo.png"] = EmbeddedMetadata("Resources/logo.png", "My.Custom.RootNamespace.Resources.logo.png")
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task EmbeddedResourceConflictWithCopyFile()
    {
        // An embedded resource and a copy-to-output file generating the same property name
        // in the same directory must be reported as a conflict.
        var additionalFiles = new[]
        {
            CreateAdditionalText("config.json", "content"),
            CreateAdditionalText("config_json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["config.json"] = EmbeddedMetadata("config.json", "TestAssembly.config.json"),
            ["config_json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "config_json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task EmbeddedResourceWithMsBuildProperties()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Resources/logo.png", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Resources/logo.png"] = EmbeddedMetadata("Resources/logo.png", "TestAssembly.Resources.logo.png")
        };

        var globalOptions = new Dictionary<string, string>
        {
            ["build_property.MSBuildProjectFullPath"] = "C:/Projects/MyApp/MyApp.csproj",
            ["build_property.SolutionPath"] = "C:/Projects/MySolution.sln"
        };

        return Verify(RunGenerator(additionalFiles, metadata, globalOptions));
    }

    [Test]
    public Task ExtensionWithInvalidIdentifierCharacters()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("Dockerfile.linux-arm64", "content"),
            CreateAdditionalText("backup.txt~", "content"),
            CreateAdditionalText("notes.c++", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["Dockerfile.linux-arm64"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "Dockerfile.linux-arm64"
            },
            ["backup.txt~"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "backup.txt~"
            },
            ["notes.c++"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "notes.c++"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ConflictBetweenKeywordFileAndUnderscoreFile()
    {
        var additionalFiles = new[]
        {
            CreateAdditionalText("class.json", "content"),
            CreateAdditionalText("class_json", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["class.json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "class.json"
            },
            ["class_json"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = "class_json"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task LinkWithBackslashes()
    {
        // Outside Windows, MSBuild can pass a Link through with its backslashes intact.
        // The tree must be the same as for forward slashes on every platform.
        var additionalFiles = new[]
        {
            CreateAdditionalText("../SharedAssets/logo.png", "content")
        };

        var metadata = new Dictionary<string, Dictionary<string, string>>
        {
            ["../SharedAssets/logo.png"] = new()
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = @"Assets\Images\logo.png"
            }
        };

        return Verify(RunGenerator(additionalFiles, metadata));
    }

    [Test]
    public Task ConflictBetweenDirectoryAndFile() =>
        Verify(RunGeneratorForFiles("config_json/inner.txt", "config.json", "valid.txt"));

    [Test]
    public Task ConflictBetweenDirectories() =>
        Verify(RunGeneratorForFiles("my-dir/a.txt", "my_dir/b.txt", "valid.txt"));

    [Test]
    public Task ConflictBetweenNestedDirectories() =>
        Verify(RunGeneratorForFiles("Top/v1.0/a.txt", "Top/v1_0/b.txt", "Top/valid.txt"));

    [Test]
    public Task ConflictBetweenDirectoryAndSiblingDirectoryType() =>
        Verify(RunGeneratorForFiles("Foo/a.txt", "FooType/b.txt"));

    [Test]
    public Task RootDirectoryNamedProjectFiles() =>
        Verify(RunGeneratorForFiles("ProjectFiles/a.txt", "valid.txt"));

    [Test]
    public Task FileNamedAsEnclosingType() =>
        Verify(RunGeneratorForFiles("Config/ConfigType", "Config/valid.json"));

    [Test]
    public Task MembersHidingInheritedMembers() =>
        // directories and files named like members of ProjectDirectory or object get the new modifier
        Verify(RunGeneratorForFiles("Docs/Path/a.txt", "Docs/Info/b.txt", "Docs/Length/e.txt", "Docs/Sub/Path/c.txt", "Docs/ToString", "ToString/d.txt", "Equals"));

    [Test]
    public Task ReservedNameWithExtensionIsNotAConflict() =>
        // these generate ProjectFile_json, SolutionFile_xml and SolutionFile_Backup, none of which is reserved
        Verify(RunGeneratorForFiles("ProjectFile.json", "SolutionFile.xml", "SolutionFile.Backup/a.txt"));

    [Test]
    public Task ReservedDirectoryIsReportedOnce() =>
        Verify(RunGeneratorForFiles("SolutionDirectory/a.json", "SolutionDirectory/Sub/b.json", "valid.txt"));

    static GeneratorDriver RunGeneratorForFiles(params string[] files)
    {
        var additionalFiles = files
            .Select(_ => CreateAdditionalText(_, "content"))
            .ToArray();

        var metadata = files.ToDictionary(
            _ => _,
            _ => new Dictionary<string, string>
            {
                ["build_metadata.AdditionalFiles.ProjectFilesGenerator"] = _
            });

        return RunGenerator(additionalFiles, metadata);
    }

    static Dictionary<string, string> EmbeddedMetadata(string relativePath, string resourceName) =>
        new()
        {
            ["build_metadata.AdditionalFiles.ProjectFilesEmbeddedResource"] = relativePath,
            ["build_metadata.AdditionalFiles.ProjectFilesEmbeddedResourceName"] = resourceName
        };

    static AdditionalText CreateAdditionalText(string path, string content) =>
        new MockAdditionalText(path, content);

    static GeneratorDriver RunGenerator(
        AdditionalText[] additionalFiles,
        Dictionary<string, Dictionary<string, string>> metadata,
        Dictionary<string, string>? globalOptions = null)
    {
        var options = globalOptions != null
            ? new MockOptionsProvider(metadata, globalOptions)
            : new MockOptionsProvider(metadata);

        // ProjectFiles.props writes a manifest and passes that single file to the generator.
        // Build the same manifest from the inputs the tests describe.
        var manifest = new MockAdditionalText(
            "obj/ProjectFiles.manifest.txt",
            BuildManifest(additionalFiles, metadata, globalOptions));

        return CSharpGeneratorDriver
            .Create(new Generator())
            .AddAdditionalTexts([manifest])
            .WithUpdatedAnalyzerConfigOptions(options)
            .RunGenerators(CreateCompilation());
    }

    static string BuildManifest(
        AdditionalText[] additionalFiles,
        Dictionary<string, Dictionary<string, string>> metadata,
        Dictionary<string, string>? globalOptions)
    {
        var builder = new StringBuilder();

        // the props leave out a path that MSBuild reports as undefined
        void AppendPath(string kind, string property)
        {
            if (globalOptions != null &&
                globalOptions.TryGetValue(property, out var value) &&
                value != "*Undefined*")
            {
                builder.AppendLine($"{kind}|{value}");
            }
        }

        AppendPath("Project", "build_property.MSBuildProjectFullPath");
        AppendPath("Solution", "build_property.SolutionPath");

        foreach (var file in additionalFiles)
        {
            if (!metadata.TryGetValue(file.Path, out var values))
            {
                continue;
            }

            if (values.TryGetValue("build_metadata.AdditionalFiles.ProjectFilesGenerator", out var relativePath))
            {
                builder.AppendLine($"File|{relativePath}");
            }
            else if (values.TryGetValue("build_metadata.AdditionalFiles.ProjectFilesEmbeddedResource", out var resourcePath) &&
                     values.TryGetValue("build_metadata.AdditionalFiles.ProjectFilesEmbeddedResourceName", out var resourceName))
            {
                builder.AppendLine($"Resource|{resourcePath}|{resourceName}");
            }
        }

        return builder.ToString();
    }

    [Test]
    public Task ManifestPathsWithHashAndSemicolon()
    {
        // these characters end a value in the generated .editorconfig, so paths come from the manifest
        var manifest = new MockAdditionalText(
            "obj/ProjectFiles.manifest.txt",
            """
            Project|C:/Code/C#/My;App/MyApp.csproj
            Solution|C:/Code/C#/MySolution.sln
            File|Docs/C#/note.txt
            File|a;b.txt
            Resource|Resources/C#/logo.png|My#App.Resources.logo.png
            """);

        var driver = CSharpGeneratorDriver
            .Create(new Generator())
            .AddAdditionalTexts([manifest])
            .RunGenerators(CreateCompilation());

        return Verify(driver);
    }

    [Test]
    public Task FileThatIsAlsoAnEmbeddedResource()
    {
        // exposed once, as the resource
        var manifest = new MockAdditionalText(
            "obj/ProjectFiles.manifest.txt",
            """
            File|data.json
            Resource|data.json|TestAssembly.data.json
            File|other.txt
            File|other.txt
            """);

        var driver = CSharpGeneratorDriver
            .Create(new Generator())
            .AddAdditionalTexts([manifest])
            .RunGenerators(CreateCompilation());

        return Verify(driver);
    }

    static CSharpCompilation CreateCompilation() =>
        CSharpCompilation.Create(
            "TestAssembly",
            [],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new(OutputKind.DynamicallyLinkedLibrary));
}
