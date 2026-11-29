namespace Flow.Infrastructure;

/// <summary>Lokalizacje plików aplikacji.</summary>
public static class AppPaths
{
    /// <summary>
    /// Katalog danych: %LOCALAPPDATA%\Flow (można nadpisać zmienną środowiskową FLOW_DATA_DIR).
    /// </summary>
    public static string DataDir { get; private set; } = ResolveDataDir();

    public static string DatabasePath => Path.Combine(DataDir, "flow.db");
    public static string FilesDir => Path.Combine(DataDir, "Files");
    public static string BackupsDir => Path.Combine(DataDir, "Backups");
    public static string LogsDir => Path.Combine(DataDir, "Logs");

    public static string DefaultPdfDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Flow", "PDF");

    public static string ConnectionString => $"Data Source={DatabasePath}";

    private static string ResolveDataDir()
    {
        var overrideDir = Environment.GetEnvironmentVariable("FLOW_DATA_DIR");
        return !string.IsNullOrWhiteSpace(overrideDir)
            ? overrideDir
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Flow");
    }

    public static void SetDataDir(string dir) => DataDir = dir;

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(FilesDir);
        Directory.CreateDirectory(BackupsDir);
        Directory.CreateDirectory(LogsDir);
    }
}
