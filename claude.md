# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this repo is

A Roslyn C# incremental source generator (`ProjectFiles`) that emits a strongly-typed static API for every file marked with `CopyToOutputDirectory` (`PreserveNewest`/`Always`). Packaged as a NuGet analyzer.

## Build and test

Requires .NET SDK 11.0.100+ (pinned via `global.json`). The analyzer is compiled against the Roslyn that SDK ships (5.12), so `Microsoft.CodeAnalysis.CSharp` in `src/Directory.Packages.props`, `MinimumSdkVersion` in `ProjectFiles.props` and the `roslyn5.12` package folder in `ProjectFiles.csproj` must move together.

```bash
dotnet build src --configuration Release
dotnet build IntegrationTests --configuration Release
# Project-level build without $(SolutionDir) — must not break:
dotnet build src/ConsumingTests/ConsumingTests.csproj --configuration Release --force

dotnet test src --configuration Release --no-build --no-restore
dotnet test IntegrationTests --configuration Release --no-build --no-restore
dotnet test src/ConsumingTests/ConsumingTests.csproj --configuration Release --no-build --no-restore
```

Run a single test: `dotnet test src/Tests/Tests.csproj --filter "FullyQualifiedName~GeneratorTest.SingleFileAtRoot"`

## Architecture

### Two-sided design: MSBuild props + generator

1. `src/ProjectFiles/buildTransitive/ProjectFiles.props` — ships in the NuGet package. Before compilation it writes `obj/.../ProjectFiles.manifest.txt` and adds that single file to `AdditionalFiles`. The manifest has one line per entry: `Project|path`, `Solution|path`, `File|path` for `None`/`Content` items with `CopyToOutputDirectory` (using `%(Link)` if present), and `Resource|path|name` for embedded resources. A manifest is used (rather than one `AdditionalFiles` item per file) so editing a copied file does not recompile the project, and because values passed through the generated `.editorconfig` are cut at `#` or `;`. Only `ImplicitUsings` is exposed via `CompilerVisibleProperty`.
2. `src/ProjectFiles/Generator.cs` (`IIncrementalGenerator`) — parses the manifest (`Manifest.cs`) and emits three (optionally four) files: `ProjectFiles.g.cs`, `ProjectFiles.ProjectDirectory.g.cs`, `ProjectFiles.ProjectFile.g.cs`, plus `ProjectFiles.GlobalUsings.g.cs` when `ImplicitUsings` is on.

The two base-class files (`ProjectDirectory.cs`, `ProjectFile.cs`) live in `src/Templates/` and are pulled into `ProjectFiles.csproj` as `EmbeddedResource`s — the `Templates` project itself is a multi-target compile check (every TFM from `net461` to `net10.0`) to ensure the templates stay portable.

### Conflict detection (before codegen)

`Generator.cs` runs two passes and reports diagnostics `PROJFILES001`–`PROJFILES004`:
- Reserved-name conflicts (`ProjectDirectory`, `ProjectFile`, `SolutionDirectory`, `SolutionFile`, `GitRepoDirectory`) for root files/directories.
- Duplicate property names within the same directory (e.g. `config.json` vs `config_json` → both become `config_json`).

Conflicting files are stripped from the tree; the rest still generate.

Identifier generation lives in `Identifier.cs` + `KeywordDetect.cs`. `ToFilePropertyName` produces `<name>_<ext-lowercased>`; dot-files (`.env`) are handled specially. File paths in emitted code are always forward-slashed.

Language version is enforced: the generator emits `PROJFILES003` and bails if the consuming compilation is pre-C# 14.

When no `SolutionPath` is provided by MSBuild, `SolutionDirectoryFinder.cs` walks up (bounded, stops at a `.git` dir) looking for `.sln`/`.slnx`.

`GitRepoDirectoryFinder.cs` walks up from the project file to the nearest directory containing `.git` (directory or file) and the generator emits it as `ProjectFiles.GitRepoDirectory`; omitted when the project is not in a git repo.

### Analyzer and code fix

`src/ProjectFiles.Analyzers/` (diagnostic descriptors in `DiagnosticDescriptors.cs`, release tracking in `AnalyzerReleases.*.md`) and `src/ProjectFiles.CodeFixes/` are separate `netstandard2.0` projects, not packable themselves. `ProjectFiles.csproj` references them only for build order and packs their DLLs into the same `analyzers/dotnet/roslyn5.12/cs` folder as the generator. The code fix needs `Microsoft.CodeAnalysis.CSharp.Workspaces`, which a generator assembly must not reference, so it cannot live in `ProjectFiles.csproj`.

The analyzers find the generated types through `ProjectFilesSymbols.cs` (`ProjectFilesGenerator.ProjectFiles`, `ProjectDirectory`, `ProjectFile` in the compilation's own assembly) and do nothing when they are absent. Generated code is not analyzed.

- `PROJFILES006` (`PathCombineAnalyzer`) reports `Path.Combine` arguments that come before one of the five MSBuild-derived properties (fully qualified, so `Path.Combine` discards everything before them). Copied-file properties are relative to the output directory and are deliberately not reported.
- `PROJFILES007` (Info, same analyzer, only when 006 does not apply) suggests the `+` operator for `Path.Combine(<ProjectDirectory>, ...)` whose later arguments are strings, directories, or a file as the last argument. Rooted string constants are skipped.
- `PROJFILES008` (`FullyQualifiedJoinAnalyzer`) reports a fully qualified property after the first argument of `Path.Join`, or on the right of a `ProjectDirectory`/`ProjectFile` `+` operator. Neither restarts from a rooted path, so the result is broken. The template operators win over string concatenation, so `"text" + ProjectFiles.ProjectDirectory` is a join too.
- `PROJFILES009` (`StringLiteralPathAnalyzer`, Info) matches a string literal passed to a path parameter of a `System.IO` method or constructor against the paths in the generated syntax (`new("Config/appsettings.json")` initializers, `ProjectDirectory("Config")` base calls). A literal resolved from another path (an argument after the first of `Path.Combine`/`Path.Join`, the `path` of `Path.GetFullPath(path, basePath)`) is matched only when that path is `AppContext.BaseDirectory`, `AppDomain.BaseDirectory` or `ProjectFiles.ProjectDirectory`; symbolic link targets and `DirectoryInfo.CreateSubdirectory` never are.
- `PROJFILES010` (`InstanceMemberAnalyzer`, Info) matches a static `File`/`Directory` method against a template instance method with the same name, return type and remaining parameters, plus `Path.GetFullPath` → `FullPath` and `new FileInfo`/`new DirectoryInfo` → `Info`. A template member hidden by a generated member of the same name (a subdirectory named `Info`) is not reported.

The 006 and 008 `Path.Join` fixes share `DiscardedArguments.cs`. When a fix replaces a `string`-returning expression with a `ProjectDirectory`/`ProjectFile` one, it goes through `TypedReplacement.cs`: the typed form is kept only where it is converted to `string` (or is a `var` local whose every use is), otherwise `.Path` is appended. This matters beyond compiling: `ProjectDirectory + ".txt"` joins paths where `string + ".txt"` concatenates.

### Test strategy

`src/Tests/` is the unit-test project — drives the generator in-memory with `CSharpGeneratorDriver` and snapshot-verifies every output with **Verify** (`Verify.SourceGenerators`, `Verify.NUnit`). Each test produces three `.verified.*` files (one per emitted source) plus a `.verified.txt` for diagnostics.

When changing the generator, expect many `*.received.*` files — review and promote them via the Verify diff tool.

The four consumption surfaces each exercise a different integration path and should all keep building:
- `src/ConsumingTests/` — uses the generator via `ProjectReference` with `OutputItemType="Analyzer"` (imports `buildTransitive/ProjectFiles.props` manually).
- `src/NugetTests/` — consumes the NuGet package built into `nugets/`.
- `IntegrationTests/IntegrationTests/` — multi-TFM (`net471;net48;net8.0;net9.0;net10.0`) NuGet consumer, also asserts `ImplicitUsings=true` flow.
- `src/Tests/` — pure generator unit tests, no consumption.

`src/ProjectFiles.Analyzers.Tests/` runs the real generator once (`TestProject.cs`) and adds its output to an `AdhocWorkspace` project with the test source, so analyzer tests bind against the members the generator really emits. Analyzer tests assert on the diagnostics; code fix tests snapshot the fixed source with Verify and fail if the fixed code no longer compiles. The manifest points at the test assembly as the project file, since `GitRepoDirectory` is only emitted for a project file that exists inside a git repo.

`IntegrationTests/nuget.config` and `src/NugetTests/nuget.config` add `../nugets` as a local feed so `PackageReference Include="ProjectFiles"` picks up a locally-packed build (the latter also overrides the `signatureValidationMode=require` from `src/nuget.config`, since the local package is unsigned). The `ProjectFiles` package version is pinned to `$(Version)` in `src/Directory.Packages.props` / `IntegrationTests/Directory.Packages.props`.

`NugetTests` consumes the locally-packed nuget, so it is **not** in `src/ProjectFiles.slnx` (the package won't exist at restore time during a clean `dotnet build src`). It is built/tested as a separate step in `.github/workflows/build.yml` after `src` has been packed.

## Conventions

- Central package versions: `src/Directory.Packages.props`, `IntegrationTests/Directory.Packages.props`.
- `TreatWarningsAsErrors=true` and `EnforceCodeStyleInBuild=true` project-wide (see `src/Directory.Build.props`).
- Readme code snippets are synced by `MarkdownSnippets.MsBuild` — `mdsnippets.json` with `InPlaceOverwrite`. Don't hand-edit the `<!-- snippet: -->` blocks in `readme.md`; edit the source file and rebuild.
- `src/Directory.Build.props` carries the package `<Version>` — bump it there when shipping.
