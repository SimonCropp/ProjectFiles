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
        description: "A ProjectDirectory combined with a relative path using the + operator gives a ProjectDirectory, rather than the string Path.Combine returns. The + operator joins with '/', where Path.Combine uses the platform separator.",
        helpLinkUri: "https://github.com/SimonCropp/ProjectFiles#projfiles007");
}
