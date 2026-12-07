public static class DiagnosticDescriptors
{
    public static readonly DiagnosticDescriptor PROJFILES006 = new(
        id: "PROJFILES006",
        title: "Path.Combine discards the arguments before a fully qualified ProjectFiles path",
        messageFormat: "'{0}' is a fully qualified path, so Path.Combine discards the arguments before it",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "ProjectFiles.ProjectDirectory, ProjectFile, SolutionDirectory, SolutionFile and GitRepoDirectory are fully qualified paths. Path.Combine starts again from the last fully qualified argument it is given, so every argument before one of these is discarded. Remove those arguments, or the whole Path.Combine when nothing follows.",
        helpLinkUri: "https://github.com/SimonCropp/ProjectFiles#projfiles006");

    public static readonly DiagnosticDescriptor PROJFILES007 = new(
        id: "PROJFILES007",
        title: "Combine a ProjectDirectory with the + operator",
        messageFormat: "'{0}' is a ProjectDirectory, so it can be combined with the + operator instead of Path.Combine",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "A ProjectDirectory combined with relative paths, directories or a file using the + operator gives a ProjectDirectory or ProjectFile, rather than the string Path.Combine returns. The + operator joins with '/', where Path.Combine uses the platform separator.",
        helpLinkUri: "https://github.com/SimonCropp/ProjectFiles#projfiles007");

    public static readonly DiagnosticDescriptor PROJFILES008 = new(
        id: "PROJFILES008",
        title: "A fully qualified ProjectFiles path is joined after other parts",
        messageFormat: "'{0}' is a fully qualified path, so joining it after other parts gives a broken path",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "ProjectFiles.ProjectDirectory, ProjectFile, SolutionDirectory, SolutionFile and GitRepoDirectory are fully qualified paths. Unlike Path.Combine, Path.Join and the ProjectDirectory + operator do not start again from a rooted path, so joining one after other parts gives a path such as 'prefix/C:/Projects/MyApp/'. Remove the parts before it.",
        helpLinkUri: "https://github.com/SimonCropp/ProjectFiles#projfiles008");

    public static readonly DiagnosticDescriptor PROJFILES009 = new(
        id: "PROJFILES009",
        title: "Use the generated property for a project file path",
        messageFormat: "'{0}' is generated as {1}",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "A string literal passed as a path to a System.IO API matches the path of a file or directory that ProjectFiles generates a property for. The property turns a typo, or a file that is renamed or no longer copied, into a compile error.",
        helpLinkUri: "https://github.com/SimonCropp/ProjectFiles#projfiles009");

    public static readonly DiagnosticDescriptor PROJFILES010 = new(
        id: "PROJFILES010",
        title: "Use the ProjectFile or ProjectDirectory member",
        messageFormat: "Use the {1} member of '{0}' instead of {2}",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "ProjectFile and ProjectDirectory have members that do the same as these System.IO calls, such as file.ReadAllText() for File.ReadAllText(file) and directory.Info for new DirectoryInfo(directory).",
        helpLinkUri: "https://github.com/SimonCropp/ProjectFiles#projfiles010");
}
