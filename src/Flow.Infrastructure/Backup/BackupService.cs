using System.IO.Compression;
using System.Text.Json;
using Flow.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Flow.Infrastructure.Backup;

public sealed record BackupManifest(
    int SchemaVersion,
    string AppVersion,
    DateTime CreatedAtUtc,
    int AttachedFilesCount);

public sealed record BackupInfo(
    string FilePath,
    string FileName,
    DateTime CreatedAt,
    long SizeBytes);

/// <summary>
/// Tworzenie i przywracanie spójnych kopii zapasowych (baza SQLite + załączone pliki modeli).
/// Plik kopii jest archiwum ZIP z rozszerzeniem .flowbackup.
/// </summary>
public sealed class BackupService
{
    public const string FileExtension = ".flowbackup";
    public const string FileDialogFilter = "Kopia zapasowa Flow (*.flowbackup;*.zip)|*.flowbackup;*.zip|Wszystkie pliki|*.*";
    private const string DbEntryName = "flow.db";
    private const string ManifestEntryName = "manifest.json";

    public async Task CreateBackupAsync(string targetPath)
    {
        AppPaths.EnsureDirectories();
        var dir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var tempDb = Path.Combine(Path.GetTempPath(), $"flow_backup_{Guid.NewGuid():N}.db");
        var tempZip = targetPath + ".tmp";
        try
        {
            // Spójna kopia online przez SQLite Backup API
            await using (var src = new SqliteConnection(AppPaths.ConnectionString))
            await using (var dst = new SqliteConnection($"Data Source={tempDb};Pooling=False"))
            {
                await src.OpenAsync();
                await dst.OpenAsync();
                src.BackupDatabase(dst);
            }

            if (File.Exists(tempZip)) File.Delete(tempZip);
            int filesCount = 0;
            using (var zip = ZipFile.Open(tempZip, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(tempDb, DbEntryName, CompressionLevel.Optimal);

                if (Directory.Exists(AppPaths.FilesDir))
                {
                    foreach (var file in Directory.EnumerateFiles(AppPaths.FilesDir, "*", SearchOption.TopDirectoryOnly))
                    {
                        var name = Path.GetFileName(file);
                        zip.CreateEntryFromFile(file, $"Files/{name}", CompressionLevel.Fastest);
                        filesCount++;
                    }
                }

                var manifest = new BackupManifest(1, "1.0.0", DateTime.UtcNow, filesCount);
                var entry = zip.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
                await using var s = entry.Open();
                await JsonSerializer.SerializeAsync(s, manifest, new JsonSerializerOptions { WriteIndented = true });
            }

            File.Move(tempZip, targetPath, overwrite: true);
        }
        finally
        {
            TryDelete(tempDb);
            TryDelete(tempZip);
        }
    }

    /// <summary>Sprawdza, czy archiwum jest poprawną kopią zapasową Flow.</summary>
    public BackupManifest ValidateBackup(string archivePath)
    {
        if (!File.Exists(archivePath))
            throw new FileNotFoundException("Nie znaleziono pliku kopii zapasowej.", archivePath);

        using var zip = ZipFile.OpenRead(archivePath);
        var dbEntry = zip.GetEntry(DbEntryName)
            ?? throw new InvalidDataException("Archiwum nie zawiera bazy danych (flow.db).");

        // Walidacja nagłówka SQLite ("SQLite format 3\0")
        using (var s = dbEntry.Open())
        {
            var header = new byte[16];
            int read = s.Read(header, 0, header.Length);
            var sig = System.Text.Encoding.ASCII.GetString(header, 0, Math.Min(read, 15));
            if (sig != "SQLite format 3")
                throw new InvalidDataException("Plik flow.db w archiwum nie jest poprawną bazą SQLite.");
        }

        var manifestEntry = zip.GetEntry(ManifestEntryName);
        if (manifestEntry != null)
        {
            using var ms = manifestEntry.Open();
            var parsed = JsonSerializer.Deserialize<BackupManifest>(ms);
            if (parsed != null) return parsed;
        }

        int files = zip.Entries.Count(e => e.FullName.StartsWith("Files/", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(e.Name));
        return new BackupManifest(1, "nieznana", File.GetLastWriteTimeUtc(archivePath), files);
    }

    /// <summary>
    /// Przywraca bazę i pliki z archiwum. Przed nadpisaniem robi automatyczną kopię bezpieczeństwa.
    /// </summary>
    public async Task<string> RestoreBackupAsync(string archivePath)
    {
        ValidateBackup(archivePath);
        AppPaths.EnsureDirectories();

        // Kopia bezpieczeństwa bieżącego stanu
        string safetyPath = "";
        if (File.Exists(AppPaths.DatabasePath))
        {
            safetyPath = Path.Combine(AppPaths.BackupsDir, $"przed_przywroceniem_{DateTime.Now:yyyyMMdd_HHmmss}{FileExtension}");
            await CreateBackupAsync(safetyPath);
        }

        var stagingDir = Path.Combine(Path.GetTempPath(), $"flow_restore_{Guid.NewGuid():N}");
        Directory.CreateDirectory(stagingDir);
        try
        {
            var stagedDb = Path.Combine(stagingDir, DbEntryName);
            var stagedFiles = Path.Combine(stagingDir, "Files");
            Directory.CreateDirectory(stagedFiles);

            using (var zip = ZipFile.OpenRead(archivePath))
            {
                zip.GetEntry(DbEntryName)!.ExtractToFile(stagedDb, overwrite: true);
                foreach (var entry in zip.Entries.Where(e =>
                             e.FullName.StartsWith("Files/", StringComparison.OrdinalIgnoreCase) &&
                             !string.IsNullOrEmpty(e.Name)))
                {
                    var safeName = Path.GetFileName(entry.Name);
                    if (string.IsNullOrEmpty(safeName)) continue;
                    entry.ExtractToFile(Path.Combine(stagedFiles, safeName), overwrite: true);
                }
            }

            // Zamknij wszystkie pule połączeń SQLite przed podmianą pliku bazy
            SqliteConnection.ClearAllPools();

            TryDelete(AppPaths.DatabasePath + "-wal");
            TryDelete(AppPaths.DatabasePath + "-shm");
            File.Copy(stagedDb, AppPaths.DatabasePath, overwrite: true);

            // Podmień katalog Files
            if (Directory.Exists(AppPaths.FilesDir))
            {
                foreach (var existing in Directory.EnumerateFiles(AppPaths.FilesDir))
                    TryDelete(existing);
            }
            Directory.CreateDirectory(AppPaths.FilesDir);
            foreach (var f in Directory.EnumerateFiles(stagedFiles))
                File.Copy(f, Path.Combine(AppPaths.FilesDir, Path.GetFileName(f)), overwrite: true);

            // Uruchom ewentualne migracje na przywróconej bazie
            await using var ctx = FlowDbContext.Create();
            await ctx.Database.MigrateAsync();
            DatabaseInitializer.EnsureSchema(ctx);

            return safetyPath;
        }
        finally
        {
            try { Directory.Delete(stagingDir, recursive: true); } catch { }
        }
    }

    /// <summary>Wykonuje automatyczną kopię zapasową i usuwa najstarsze ponad limit.</summary>
    public async Task CreateAutomaticBackupAsync(int keepCount)
    {
        if (!File.Exists(AppPaths.DatabasePath)) return;
        AppPaths.EnsureDirectories();
        var path = Path.Combine(AppPaths.BackupsDir, $"auto_{DateTime.Now:yyyyMMdd_HHmmss}{FileExtension}");
        await CreateBackupAsync(path);

        if (keepCount > 0)
        {
            var autos = Directory.EnumerateFiles(AppPaths.BackupsDir, $"auto_*{FileExtension}")
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .Skip(keepCount)
                .ToList();
            foreach (var old in autos) TryDelete(old);
        }
    }

    public List<BackupInfo> ListBackups()
    {
        if (!Directory.Exists(AppPaths.BackupsDir)) return [];
        return Directory.EnumerateFiles(AppPaths.BackupsDir, $"*{FileExtension}")
            .Select(p => new FileInfo(p))
            .OrderByDescending(f => f.LastWriteTime)
            .Select(f => new BackupInfo(f.FullName, f.Name, f.LastWriteTime, f.Length))
            .ToList();
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
