namespace Flow.Infrastructure.Files;

/// <summary>Przechowywanie zaimportowanych plików (G-code / 3MF / STL) w katalogu danych aplikacji.</summary>
public static class FileStorageService
{
    public static string StoreFile(string sourcePath)
    {
        AppPaths.EnsureDirectories();
        var ext = Path.GetExtension(sourcePath).ToLowerInvariant();
        var storedName = $"{Guid.NewGuid():N}{ext}";
        var dest = Path.Combine(AppPaths.FilesDir, storedName);
        File.Copy(sourcePath, dest, overwrite: true);
        return storedName;
    }

    public static string? ResolvePath(string? storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName)) return null;
        var safe = Path.GetFileName(storedFileName);
        var full = Path.Combine(AppPaths.FilesDir, safe);
        return File.Exists(full) ? full : null;
    }

    public static void DeleteIfUnused(string? storedFileName)
    {
        var path = ResolvePath(storedFileName);
        if (path != null)
        {
            try { File.Delete(path); } catch { }
        }
    }
}
