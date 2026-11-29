using System.Diagnostics;
using Flow.Infrastructure.Backup;
using Flow.Infrastructure.Data;
using Flow.Infrastructure.Pdf;

namespace Flow.App;

/// <summary>Prosty kontener współdzielonych usług aplikacji.</summary>
public sealed class AppServices
{
    public DataService Data { get; } = new();
    public BackupService Backup { get; } = new();
    public PdfService Pdf { get; } = new();

    public event Action<string, bool>? ToastRequested;
    public event Action? CatalogChanged;
    public event Action? DatabaseRestored;

    public void Notify(string message, bool isError = false) => ToastRequested?.Invoke(message, isError);
    public void RaiseCatalogChanged() => CatalogChanged?.Invoke();
    public void RaiseDatabaseRestored() => DatabaseRestored?.Invoke();

    public static void OpenWithDefaultApp(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch { }
    }
}
