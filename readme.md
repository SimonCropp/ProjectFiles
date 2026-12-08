# <img src="https://raw.githubusercontent.com/SimonCropp/ProjectFiles/master/src/icon.png" height="40px"> ProjectFiles Source Generator

[![Build status](https://github.com/SimonCropp/ProjectFiles/actions/workflows/build.yml/badge.svg)](https://github.com/SimonCropp/ProjectFiles/actions/workflows/build.yml)
[![NuGet Status](https://img.shields.io/nuget/v/ProjectFiles.svg)](https://www.nuget.org/packages/ProjectFiles/)


A C# source generator that provides strongly-typed, compile-time access to project files marked with `CopyToOutputDirectory`, and to `EmbeddedResource` files, in the `.csproj` file.

Creates a type-safe API for accessing files that are copied to the projects output directory or embedded into the assembly, eliminating magic strings and providing IntelliSense support for file paths and manifest resource names.

**See [Milestones](../../milestones?state=closed) for release notes.**


## Minimum SDK

A minimum of SDK 11.0.100 is required.


## NuGet package

https://nuget.org/packages/ProjectFiles/

    PM> Install-Package ProjectFiles


## Features

- **Strongly-typed access** to project files via generated classes and properties
- **Embedded resource access** - strongly-typed access to `EmbeddedResource` files with helpers to read the embedded stream
- **Compile-time safety** - typos in file paths become compilation errors
- **MSBuild property access** - automatic properties for project and solution paths
- **IntelliSense support** - discover available files through IDE autocomplete
- **Automatic synchronization** - regenerates when project files change
- **Hierarchical structure** - mirrors the project's directory structure
- **Glob pattern support** - handles wildcard patterns including `**` recursive patterns
- **Smart naming** - converts file/directory names to valid C# identifiers
- **Analyzers** - report fully qualified ProjectFiles paths that `Path.Combine` discards or that `Path.Join` and `+` join into a broken path, and suggest the `+` operator, the generated property for a string literal path, and the `ProjectFile` or `ProjectDirectory` member for a `System.IO` call, with code fixes


## Setup

Mark files with `CopyToOutputDirectory` set to either `PreserveNewest` or `Always`:

```xml
<ItemGroup>
  <None Update="Config\appsettings.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>

  <Content Include="RecursiveDirectory\**\*.txt">
    <CopyToOutputDirectory>Always</CopyToOutputDirectory>
  </Content>

  <None Include="SpecificDirectory\Dir1\*.txt">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```


### Include vs Update - IMPORTANT

**Critical difference:**

**Include**: Use this to add ANY file to the collection.

```xml
<Content Include="myfile.txt">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</Content>
```

**Update**: ONLY works for files that are already in the collection (typically SDK-default files in web projects like `appsettings.json`, `web.config`, etc.). Using `Update` on a file that isn't already in the collection will do nothing.

```xml
<!-- This ONLY works if appsettings.json is already in @(Content) -->
<Content Update="appsettings.json">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</Content>
```

**Recommendation**: Use `Include` for additional custom files. Only use `Update` when modifying SDK-default Content items in web projects.


## MSBuild Default Properties

The generator automatically exposes MSBuild project and solution paths as strongly-typed properties. These are always available regardless of which files are marked with `CopyToOutputDirectory`.


### Available Properties

Five properties are automatically generated when their corresponding values are available:

- **`ProjectFiles.ProjectDirectory`** - The project's root directory (`MSBuildProjectDirectory`)
- **`ProjectFiles.ProjectFile`** - The project file path (`MSBuildProjectFullPath`)
- **`ProjectFiles.SolutionDirectory`** - The solution's root directory (`SolutionDir`)
- **`ProjectFiles.SolutionFile`** - The solution file path (`SolutionPath`)
- **`ProjectFiles.GitRepoDirectory`** - The root directory of the git repository containing the project


### Usage Example

```csharp
// Access project directory
var projectDir = ProjectFiles.ProjectDirectory;
Console.WriteLine($"Project directory: {projectDir.Path}");
// Output: C:/Projects/MyApp

// Access project file
var projectFile = ProjectFiles.ProjectFile;
Console.WriteLine($"Project file: {projectFile.Path}");
// Output: C:/Projects/MyApp/MyApp.csproj

// Access solution directory
var solutionDir = ProjectFiles.SolutionDirectory;
Console.WriteLine($"Solution directory: {solutionDir.Path}");
// Output: C:/Projects/

// Access solution file
var solutionFile = ProjectFiles.SolutionFile;
Console.WriteLine($"Solution file: {solutionFile.Path}");
// Output: C:/Projects/MySolution.sln

// Access git repository root directory
var gitRepoDir = ProjectFiles.GitRepoDirectory;
Console.WriteLine($"Git repo directory: {gitRepoDir.Path}");
// Output: C:/Projects/

// Navigate relative to project directory
var configPath = ProjectFiles.ProjectDirectory + "Config" + "app.json";

// Read project file metadata
var projectXml = XDocument.Load(ProjectFiles.ProjectFile);
```


### Property Availability

Properties are only generated when their corresponding MSBuild values are available:

| Property | MSBuild Source | When Available |
|----------|----------------|----------------|
| `ProjectDirectory` | `MSBuildProjectDirectory` | Always (when building a project) |
| `ProjectFile` | `MSBuildProjectFullPath` | Always (when building a project) |
| `SolutionDirectory` | `SolutionDir` | Only when building from a solution |
| `SolutionFile` | `SolutionPath` | Only when building from a solution |
| `GitRepoDirectory` | Nearest ancestor of the project directory containing `.git` | Only when the project is inside a git repository |

**Note**: `SolutionDirectory` and `SolutionFile` will not be available when building a standalone project file (e.g., `dotnet build MyProject.csproj`) without a solution context.

`GitRepoDirectory` is found by walking up from the project directory to the first directory containing a `.git` directory or file (worktrees and submodules use a `.git` file, so in those cases it is the worktree or submodule root).


### Reserved Names

A root-level file or directory conflicts when the property it generates has one of these names: `ProjectDirectory`, `ProjectFile`, `SolutionDirectory`, `SolutionFile`, `GitRepoDirectory`. For a file that means a file with no extension, since `ProjectFile.json` generates `ProjectFile_json`.

❌ **Invalid** - Will cause build errors:
```xml
<ItemGroup>
  <!-- ERROR: Root-level file with no extension conflicts with ProjectDirectory property -->
  <None Include="ProjectDirectory">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
  
  <!-- ERROR: Root-level directory conflicts with SolutionFile property -->
  <None Include="SolutionFile\config.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

✅ **Valid** - No conflicts:
```xml
<ItemGroup>
  <!-- OK: Files in subdirectories don't conflict -->
  <None Include="Config\ProjectDirectory.txt">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
  
  <!-- OK: generates ProjectDirectory_txt -->
  <None Include="ProjectDirectory.txt">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```


## Strong typed file access

The files can be consumed via a strong typed API:

```
[TestFixture]
public class ComsumeTests
{
    [Test]
    public void Config() =>
        IsTrue(File.Exists(ProjectFiles.Config.appsettings_json));

    [Test]
    public void Recursive() =>
        IsTrue(File.Exists(ProjectFiles.RecursiveDirectory.SomeFile_txt));

    [Test]
    public void Specific()
    {
        IsTrue(File.Exists(ProjectFiles.SpecificDirectory.Dir1.File1_txt));
        IsTrue(File.Exists(ProjectFiles.SpecificDirectory.Dir1.File2_txt));
        IsTrue(File.Exists(ProjectFiles.SpecificDirectory.Dir2.File4_txt));
        IsTrue(File.Exists(ProjectFiles.SpecificDirectory.File3_txt));
    }
```


## Embedded Resources

Files marked as `EmbeddedResource` are compiled into the assembly rather than copied to the output directory. The generator exposes them through the same hierarchical API, interleaved with `CopyToOutputDirectory` files by their directory, but typed as `EmbeddedResource` instead of `ProjectFile`.

Mark files as embedded resources:

```xml
<ItemGroup>
  <EmbeddedResource Include="Resources\logo.png" />
  <EmbeddedResource Include="Resources\template.txt" />
</ItemGroup>
```

Access them via the generated API. The manifest resource name (computed by MSBuild, honouring `RootNamespace`, `LogicalName`, etc.) is captured at compile time:

```csharp
// Access an embedded resource
var logo = ProjectFiles.Resources.logo_png;

// The manifest resource name
string name = logo.Name; // "MyApp.Resources.logo.png"

// Read the embedded stream
using var stream = logo.OpenRead();

// Or read the content directly
string template = ProjectFiles.Resources.template_txt.ReadAllText();
byte[] bytes = logo.ReadAllBytes();
```

The stream is read from the assembly that contains the generated code, so no `Assembly.GetManifestResourceStream` plumbing or magic resource-name strings are required.

> **Note:** `.resx` files are excluded - they are consumed via `ResourceManager` rather than as raw manifest streams.


## Generated Code Structure

The generator creates these files:

1. **`ProjectFiles.g.cs`** - Main entry point with directory structure
2. **`ProjectFiles.ProjectDirectory.g.cs`** - Base class for directory types
3. **`ProjectFiles.ProjectFile.g.cs`** - Base class for file types
4. **`ProjectFiles.EmbeddedResource.g.cs`** - Base class for embedded resources (only when embedded resources are present)


### Generated API Example

Given the following project structure:
```
Config/
  appsettings.json
RecursiveDirectory/
  SomeFile.txt
  SubDir/
    NestedFile.txt
SpecificDirectory/
  Dir1/
    File1.txt
    File2.txt
  Dir2/
    File4.txt
  File3.txt
```

The generator produces:

```csharp
// <auto-generated/>
#nullable enable

using ProjectFilesGenerator.Types;

namespace ProjectFilesGenerator
{
    /// <summary>Provides strongly-typed access to project files marked with CopyToOutputDirectory.</summary>
    static partial class ProjectFiles
    {
        public static ConfigType Config { get; } = new();
        public static RecursiveDirectoryType RecursiveDirectory { get; } = new();
        public static SpecificDirectoryType SpecificDirectory { get; } = new();
    }
}

namespace ProjectFilesGenerator.Types
{
    partial class ConfigType() : ProjectDirectory("Config")
    {
        public ProjectFile appsettings_json { get; } = new("Config/appsettings.json");
    }
    
    partial class RecursiveDirectoryType() : ProjectDirectory("RecursiveDirectory")
    {
        public SubDirType SubDir { get; } = new();
        public partial class SubDirType() : ProjectDirectory("RecursiveDirectory/SubDir")
        {
            public ProjectFile NestedFile_txt { get; } = new("RecursiveDirectory/SubDir/NestedFile.txt");
        }

        public ProjectFile SomeFile_txt { get; } = new("RecursiveDirectory/SomeFile.txt");
    }
    
    partial class SpecificDirectoryType() : ProjectDirectory("SpecificDirectory")
    {
        public Dir1Type Dir1 { get; } = new();
        public partial class Dir1Type() : ProjectDirectory("SpecificDirectory/Dir1")
        {
            public ProjectFile File1_txt { get; } = new("SpecificDirectory/Dir1/File1.txt");
            public ProjectFile File2_txt { get; } = new("SpecificDirectory/Dir1/File2.txt");
        }

        public Dir2Type Dir2 { get; } = new();
        public partial class Dir2Type() : ProjectDirectory("SpecificDirectory/Dir2")
        {
            public ProjectFile File4_txt { get; } = new("SpecificDirectory/Dir2/File4.txt");
        }

        public ProjectFile File3_txt { get; } = new("SpecificDirectory/File3.txt");
    }
}
```


## Usage


### Basic File Access

```csharp
// Access a file
var configFile = ProjectFiles.Config.appsettings_json;

// Get the file path
string path = configFile.Path;  // "Config/appsettings.json"

// Read the file
string json = File.ReadAllText(configFile.Path);
```


### Navigating Directories

```csharp
// Navigate through nested directories
var nestedFile = ProjectFiles.RecursiveDirectory.SubDir.NestedFile_txt;

// Access directory information
var directory = ProjectFiles.SpecificDirectory;
string dirPath = directory.Path;  // "SpecificDirectory"
```


### Working with Multiple Files

```csharp
// Access multiple files in the same directory
var dir1 = ProjectFiles.SpecificDirectory.Dir1;
var file1 = dir1.File1_txt;
var file2 = dir1.File2_txt;

// Use in LINQ queries
var allFiles = new[]
{
    dir1.File1_txt,
    dir1.File2_txt,
    ProjectFiles.SpecificDirectory.File3_txt
};

foreach (var file in allFiles)
{
    Console.WriteLine($"Processing: {file.Path}");
}
```


## Naming Conventions

The generator follows these rules when converting file and directory names to C# identifiers:


### Directory Names → Class Names (PascalCase)

- **Valid characters preserved**: `MyDirectory` → `MyDirectory`
- **Invalid characters replaced**: `my-directory` → `my_directory`
- **Leading digits prefixed**: `123folder` → `_123folder`
- **Keywords escaped**: `class` → `@class`


### File Names → Property Names (PascalCase with extension)

- **Name converted to identifier**: `appsettings.json` → `appsettings_json`
- **Extension lowercased with underscore**: `File.txt` → `File_txt`
- **Multiple dots preserved**: `app.config.json` → `app_config_json`
- **Special characters replaced**: `my-file.xml` → `my_file_xml`
- **Dot files handled**: `.gitignore` → `_gitignore`, `.env` → `_env`, `.txt` → `_txt`


### Dot Files

Files that start with a dot are supported:

```xml
<ItemGroup>
  <None Update=".gitignore">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>

  <None Update=".env">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>

  <None Update=".editorconfig">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

Access them with underscore-prefixed property names:

```csharp
// Access dot files
var gitignore = ProjectFiles._gitignore;
var envFile = ProjectFiles._env;
var editorConfig = ProjectFiles._editorconfig;

// Read contents
string ignoreRules = File.ReadAllText(ProjectFiles._gitignore);
string envVars = File.ReadAllText(ProjectFiles._env);
```

**Naming Pattern:**

- `.gitignore` → `_gitignore` (dot replaced with underscore, no extension suffix)
- `.env` → `_env`
- `.editorconfig` → `_editorconfig`
- `.txt` → `_txt`

**Important:** Avoid naming conflicts. The generator detects and reports duplicate property names:

**Example 1: Dot file conflict**
```xml
<!-- ❌ ERROR: Both generate property '_txt' -->
<ItemGroup>
  <None Update=".txt">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
  <None Update="_txt">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

**Example 2: Dots vs underscores conflict**
```xml
<!-- ❌ ERROR: Both generate property 'config_json' -->
<ItemGroup>
  <None Update="config.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
  <None Update="config_json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

Error: `PROJFILES004: Files 'config.json' and 'config_json' both generate the same property name 'config_json'. Rename one of the files to avoid the conflict.`


## Glob Pattern Support

The generator supports standard glob patterns:


### Wildcards

```xml
<!-- Single directory with wildcards -->
<None Include="Config\*.json">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
```

### Recursive Patterns

```xml
<!-- All files in directory tree -->
<Content Include="Templates\**\*.html">
  <CopyToOutputDirectory>Always</CopyToOutputDirectory>
</Content>
```

### Mixed Patterns

```xml
<!-- Specific pattern in subdirectories -->
<None Include="Data\**\schema.json">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
```


## Base Classes

Directory and File level items types.


### `ProjectDirectory`

Base class for all generated directory types:

<!-- snippet: ProjectDirectory.cs -->
<a id='snippet-ProjectDirectory.cs'></a>
```cs
namespace ProjectFilesGenerator;

using System.IO;
using System.Collections.Generic;

partial class ProjectDirectory(string path)
{
    public string Path { get; } = path;

    public string FullPath => System.IO.Path.GetFullPath(Path);

    public int Length => Path.Length;

    public override string ToString() => Path;

    public static implicit operator string(ProjectDirectory temp) =>
        temp.Path;

    public static implicit operator DirectoryInfo(ProjectDirectory temp) =>
        new(temp.Path);

    public static ProjectDirectory operator +(ProjectDirectory directory, string suffix) =>
        new(JoinPaths(directory.Path, suffix));

    public static ProjectDirectory operator +(string prefix, ProjectDirectory directory) =>
        new(JoinPaths(prefix, directory.Path));

    public static ProjectDirectory operator +(ProjectDirectory parent, ProjectDirectory child) =>
        new(JoinPaths(parent.Path, child.Path));

    public static ProjectFile operator +(ProjectDirectory directory, ProjectFile file) =>
        new(JoinPaths(directory.Path, file.Path));

    internal static string JoinPaths(string left, string right)
    {
        if (left.Length == 0)
        {
            return right;
        }

        if (right.Length == 0)
        {
            return left;
        }

        var leftEndsWithSeparator = left[left.Length - 1] is '/' or '\\';
        var rightStartsWithSeparator = right[0] is '/' or '\\';

        if (leftEndsWithSeparator && rightStartsWithSeparator)
        {
            return left.TrimEnd('/', '\\') + right;
        }

        if (leftEndsWithSeparator || rightStartsWithSeparator)
        {
            return left + right;
        }

        return left + "/" + right;
    }

    public IEnumerable<string> EnumerateDirectories() =>
        Directory.EnumerateDirectories(Path);

    public IEnumerable<string> EnumerateFiles() =>
        Directory.EnumerateFiles(Path);

    public IEnumerable<string> GetFiles() =>
        Directory.GetFiles(Path);

    public IEnumerable<string> GetDirectories() =>
        Directory.GetDirectories(Path);

    public DirectoryInfo Info => new(Path);
}
```
<sup><a href='/src/Templates/ProjectDirectory.cs#L1-L75' title='Snippet source file'>snippet source</a> | <a href='#snippet-ProjectDirectory.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### `ProjectFile`

Class for all generated file instances:

<!-- snippet: ProjectFile.cs -->
<a id='snippet-ProjectFile.cs'></a>
```cs
namespace ProjectFilesGenerator;

using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

partial class ProjectFile(string path)
{
    public string Path { get; } = path;

    public string FullPath => System.IO.Path.GetFullPath(Path);

    public int Length => Path.Length;

    public override string ToString() => Path;

    public static implicit operator string(ProjectFile temp) =>
        temp.Path;

    public static implicit operator FileInfo(ProjectFile temp) =>
        new(temp.Path);

    public static ProjectFile operator +(string prefix, ProjectFile file) =>
        new(ProjectDirectory.JoinPaths(prefix, file.Path));

    public FileStream OpenRead() =>
        File.OpenRead(Path);

    public StreamReader OpenText() =>
        File.OpenText(Path);

    public string ReadAllText() =>
        File.ReadAllText(Path);

    public string ReadAllText(Encoding encoding) =>
        File.ReadAllText(Path, encoding);

    public byte[] ReadAllBytes() =>
        File.ReadAllBytes(Path);

    public FileInfo Info => new(Path);

#if NETSTANDARD2_1_OR_GREATER || NETCOREAPP2_0_OR_GREATER
    public Task<string> ReadAllTextAsync(CancellationToken cancel = default) =>
        File.ReadAllTextAsync(Path, cancel);

    public Task<string> ReadAllTextAsync(Encoding encoding, CancellationToken cancel = default) =>
        File.ReadAllTextAsync(Path, encoding,cancel);
#else
    public Task<string> ReadAllTextAsync(CancellationToken cancel = default) =>
        Task.FromResult(File.ReadAllText(Path));

    public Task<string> ReadAllTextAsync(Encoding encoding, CancellationToken cancel = default) =>
        Task.FromResult(File.ReadAllText(Path, encoding));
#endif
}
```
<sup><a href='/src/Templates/ProjectFile.cs#L1-L57' title='Snippet source file'>snippet source</a> | <a href='#snippet-ProjectFile.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### `EmbeddedResource`

Class for all generated embedded resource instances:

<!-- snippet: EmbeddedResource.cs -->
<a id='snippet-EmbeddedResource.cs'></a>
```cs
namespace ProjectFilesGenerator;

using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

partial class EmbeddedResource(string name)
{
    public string Name { get; } = name;

    static Assembly assembly = typeof(EmbeddedResource).Assembly;

    public override string ToString() => Name;

    public static implicit operator string(EmbeddedResource resource) =>
        resource.Name;

    public Stream OpenRead() =>
        assembly.GetManifestResourceStream(Name) ??
        throw new InvalidOperationException($"Could not find embedded resource '{Name}'.");

    public StreamReader OpenText() =>
        new(OpenRead());

    public StreamReader OpenText(Encoding encoding) =>
        new(OpenRead(), encoding);

    public string ReadAllText()
    {
        using var reader = OpenText();
        return reader.ReadToEnd();
    }

    public string ReadAllText(Encoding encoding)
    {
        using var reader = OpenText(encoding);
        return reader.ReadToEnd();
    }

    public byte[] ReadAllBytes()
    {
        using var stream = OpenRead();

        if (!stream.CanSeek)
        {
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        // The length is known, so read straight into a single array of the right size
        var bytes = new byte[stream.Length];
        var offset = 0;
        while (offset < bytes.Length)
        {
            var read = stream.Read(bytes, offset, bytes.Length - offset);
            if (read == 0)
            {
                throw new EndOfStreamException($"Embedded resource '{Name}' ended before its reported length.");
            }

            offset += read;
        }

        return bytes;
    }

    public async Task<string> ReadAllTextAsync(CancellationToken cancel = default)
    {
        using var reader = OpenText();
#if NET7_0_OR_GREATER
        return await reader.ReadToEndAsync(cancel).ConfigureAwait(false);
#else
        cancel.ThrowIfCancellationRequested();
        return await reader.ReadToEndAsync().ConfigureAwait(false);
#endif
    }

    public async Task<string> ReadAllTextAsync(Encoding encoding, CancellationToken cancel = default)
    {
        using var reader = OpenText(encoding);
#if NET7_0_OR_GREATER
        return await reader.ReadToEndAsync(cancel).ConfigureAwait(false);
#else
        cancel.ThrowIfCancellationRequested();
        return await reader.ReadToEndAsync().ConfigureAwait(false);
#endif
    }
}
```
<sup><a href='/src/Templates/EmbeddedResource.cs#L1-L92' title='Snippet source file'>snippet source</a> | <a href='#snippet-EmbeddedResource.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Combining paths

A parent path (a `ProjectDirectory` or a `string`) can be combined with a relative child (a `string`, `ProjectDirectory`, or `ProjectFile`) using the `+` operator. The two paths are joined with a single `/` separator at the boundary (an existing trailing or leading separator is respected). The result type follows the child: combining with a `ProjectFile` produces a `ProjectFile`, otherwise the result is a `ProjectDirectory`. A `ProjectFile` cannot be the left operand, since a file has no children.

<!-- snippet: AddOperators -->
<a id='snippet-AddOperators'></a>
```cs
[Test]
public void Combinations()
{
    // ProjectDirectory + string
    var fileInDirectory = ProjectFiles.RecursiveDirectory + "SomeFile.txt";
    AreEqual("RecursiveDirectory/SomeFile.txt", fileInDirectory.Path);
    IsTrue(File.Exists(fileInDirectory));

    // string + ProjectDirectory
    var prefixedDirectory = "Prefix" + ProjectFiles.RecursiveDirectory;
    AreEqual("Prefix/RecursiveDirectory", prefixedDirectory.Path);

    // ProjectDirectory + ProjectDirectory
    var directoryInProject = ProjectFiles.ProjectDirectory + ProjectFiles.RecursiveDirectory;
    IsTrue(Directory.Exists(directoryInProject), directoryInProject.Path);

    // ProjectDirectory + ProjectFile
    var fileInProject = ProjectFiles.ProjectDirectory + ProjectFiles.fileAtRoot_txt;
    IsTrue(File.Exists(fileInProject), fileInProject.Path);

    // string + ProjectFile
    var prefixedFile = "Prefix" + ProjectFiles.RecursiveDirectory.SomeFile_txt;
    AreEqual("Prefix/RecursiveDirectory/SomeFile.txt", prefixedFile.Path);
}
```
<sup><a href='/src/ConsumingTests/AddOperatorTests.cs#L4-L29' title='Snippet source file'>snippet source</a> | <a href='#snippet-AddOperators' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Extending base class

These base classes can be extended with additional functionality by creating partial class definitions.

<!-- snippet: ExtendPartialTests.cs -->
<a id='snippet-ExtendPartialTests.cs'></a>
```cs
namespace ProjectFilesGenerator;

partial class ProjectDirectory
{
    /// <summary>
    /// Recursively enumerates all files in this directory and subdirectories.
    /// </summary>
    public IEnumerable<string> EnumerateFilesRecursively(string searchPattern = "*") =>
        Directory.EnumerateFiles(Path, searchPattern, SearchOption.AllDirectories);

    /// <summary>
    /// Combines this directory path with additional path segments.
    /// </summary>
    public string Combine(params string[] paths) =>
        System.IO.Path.Combine([Path, .. paths]);
}
```
<sup><a href='/src/NugetTests/ExtendPartialTests.cs#L1-L16' title='Snippet source file'>snippet source</a> | <a href='#snippet-ExtendPartialTests.cs' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


## Analyzers

The package includes Roslyn analyzers with code fixes.


### PROJFILES006

`ProjectFiles.ProjectDirectory`, `ProjectFiles.ProjectFile`, `ProjectFiles.SolutionDirectory`, `ProjectFiles.SolutionFile` and `ProjectFiles.GitRepoDirectory` are fully qualified paths. `Path.Combine` starts again from the last fully qualified argument it is given, so every argument before one of them is discarded. PROJFILES006 (a warning) reports this:

```cs
// PROJFILES006: AppContext.BaseDirectory is discarded
File.Exists(Path.Combine(AppContext.BaseDirectory, ProjectFiles.ProjectFile));
// fixed
File.Exists(ProjectFiles.ProjectFile);

// PROJFILES006: AppContext.BaseDirectory is discarded
Path.Combine(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory, "Config");
// fixed, after which PROJFILES007 suggests ProjectFiles.ProjectDirectory + "Config"
Path.Combine(ProjectFiles.ProjectDirectory, "Config");
```

The code fix removes the discarded arguments. When the fully qualified path is the last argument, the whole `Path.Combine` is replaced by it. Where the result is not converted to `string` (for example `var path = ...`), `.Path` is appended so the type stays `string`.

The paths of copied files are relative to the output directory, so `Path.Combine(AppContext.BaseDirectory, ProjectFiles.Config.appsettings_json)` is not reported.


### PROJFILES007

A `ProjectDirectory` (`ProjectFiles.ProjectDirectory`, or a generated directory such as `ProjectFiles.Config`) combined through `Path.Combine` can use the [`+` operator](#combining-paths) instead, which keeps the result typed. PROJFILES007 is a suggestion (info):

```cs
// PROJFILES007
Directory.Exists(Path.Combine(ProjectFiles.Config, "nested"));
// fixed
Directory.Exists(ProjectFiles.Config + "nested");

// PROJFILES007
var path = Path.Combine(ProjectFiles.ProjectDirectory, "Config", "app.json");
// fixed
var path = ProjectFiles.ProjectDirectory + "Config" + "app.json";

// PROJFILES007
File.Exists(Path.Combine(ProjectFiles.ProjectDirectory, ProjectFiles.Config.appsettings_json));
// fixed
File.Exists(ProjectFiles.ProjectDirectory + ProjectFiles.Config.appsettings_json);
```

The arguments after the directory can be strings, generated directories, and a generated file as the last argument, which makes the result a `ProjectFile`. The `+` operator joins with `/`, where `Path.Combine` uses the platform separator. A string argument that is a rooted constant (such as `"/data"`) is not reported, since `Path.Combine` would discard the directory before it, where `+` would append it. A string that is only known at runtime is reported, so check that it is relative before applying the fix.

The code fix keeps the code compiling and its behavior the same:

- An argument such as `name + ".json"` is parenthesized, so it is not joined as two paths.
- Where the result is not converted to `string`, `.Path` is appended. For example `Path.Combine(ProjectFiles.Config, "nested") + ".txt"` becomes `(ProjectFiles.Config + "nested").Path + ".txt"`, since `ProjectDirectory + ".txt"` would join the paths rather than concatenate.
- `var path = ...` keeps `path` a `ProjectDirectory` when every use of it converts it to `string`. Otherwise `.Path` is appended.

The PROJFILES006 code fix applies the same rule when it replaces `Path.Combine` with a fully qualified property.


### PROJFILES008

Unlike `Path.Combine`, `Path.Join` and the `ProjectDirectory` and `ProjectFile` `+` operators do not start again from a rooted path. Joining one of the fully qualified paths listed under [PROJFILES006](#projfiles006) after other parts gives a broken path, such as `bin/C:/Projects/MyApp/`. PROJFILES008 (a warning) reports this:

```cs
// PROJFILES008
Path.Join(AppContext.BaseDirectory, ProjectFiles.ProjectDirectory, "Config");
// fixed
Path.Join(ProjectFiles.ProjectDirectory, "Config");

// PROJFILES008
var directory = ProjectFiles.Config + ProjectFiles.SolutionDirectory;
// fixed
var directory = ProjectFiles.SolutionDirectory;
```

The `+` operators win over string concatenation, so `"Project: " + ProjectFiles.ProjectDirectory` joins too, giving `Project: /C:/Projects/MyApp/`. When the left operand is a `string`, a second code fix concatenates it as text instead: `"Project: " + ProjectFiles.ProjectDirectory.Path`.


### PROJFILES009

A string literal path passed to a `System.IO` method or constructor that matches a copied file or directory can use the generated property, so renaming or removing the file becomes a compile error. Both are relative paths, so the property gives the same path. PROJFILES009 is a suggestion (info):

```cs
// PROJFILES009
File.ReadAllText("Config/appsettings.json");
// fixed
File.ReadAllText(ProjectFiles.Config.appsettings_json);
```

The literal must match the generated path exactly (case included), allowing `\` separators, a leading `./` and a trailing `/`. Only parameters that take a path (such as `path`, `path2` or `sourceFileName`) are checked, so `File.WriteAllText(path, "Config/appsettings.json")` is not reported.

A literal that is resolved from another path, rather than from the current directory, names a file below that path. It is reported only when that path is the output directory (`AppContext.BaseDirectory` or `AppDomain.CurrentDomain.BaseDirectory`) or `ProjectFiles.ProjectDirectory`, since the copied files mirror both. This applies to the arguments after the first in `Path.Combine` and `Path.Join`, and to the `path` of `Path.GetFullPath(path, basePath)`. A symbolic link target and the path passed to `DirectoryInfo.CreateSubdirectory` are never reported:

```cs
// PROJFILES009
Path.Combine(AppContext.BaseDirectory, "Config/appsettings.json");
// not reported: a Config/appsettings.json below otherDirectory
Path.Combine(otherDirectory, "Config/appsettings.json");
```


### PROJFILES010

`ProjectFile` and `ProjectDirectory` have members that do common `System.IO` calls. PROJFILES010 is a suggestion (info) to use them:

```cs
// PROJFILES010
File.ReadAllText(ProjectFiles.Config.appsettings_json);
// fixed
ProjectFiles.Config.appsettings_json.ReadAllText();
```

| Call | Replacement |
|------|-------------|
| `File.ReadAllText(file)`, `File.ReadAllText(file, encoding)` | `file.ReadAllText()`, `file.ReadAllText(encoding)` |
| `File.ReadAllTextAsync(file, ...)` | `file.ReadAllTextAsync(...)` |
| `File.ReadAllBytes(file)` | `file.ReadAllBytes()` |
| `File.OpenRead(file)` | `file.OpenRead()` |
| `File.OpenText(file)` | `file.OpenText()` |
| `Directory.EnumerateFiles(directory)` | `directory.EnumerateFiles()` |
| `Directory.EnumerateDirectories(directory)` | `directory.EnumerateDirectories()` |
| `Path.GetFullPath(fileOrDirectory)` | `fileOrDirectory.FullPath` |
| `new FileInfo(file)` | `file.Info` |
| `new DirectoryInfo(directory)` | `directory.Info` |

`Directory.GetFiles` and `Directory.GetDirectories` return `string[]`, where the `ProjectDirectory` methods of the same name return `IEnumerable<string>`, so they are not reported. Nor is a member hidden by a generated file or subdirectory of the same name, such as `Info` on a directory that has an `Info` subdirectory.


## Troubleshooting


### Files Not Appearing

1. **Verify `CopyToOutputDirectory` is set**: Only files with `PreserveNewest` or `Always` are included
1. **Rebuild the project**: Sometimes the generator needs a clean rebuild to detect changes


## Path Separators

The generator normalizes all paths to use forward slashes (`/`) in the generated code, regardless of the platform. This ensures consistent behavior across Windows, Linux, and macOS.


## Performance Considerations

- **Minimal runtime overhead**: All types are instantiated once as static properties
- **No reflection**: Direct string property access for maximum performance
- **Compile-time generation**: Zero runtime code generation or discovery


## Icon

[File](https://thenounproject.com/icon/file-8149149/) designed by [Liberus PJ](https://thenounproject.com/creator/liberus-pj/) from [The Noun Project](https://thenounproject.com).
