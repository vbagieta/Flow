using Flow.Infrastructure;
using Microsoft.Maui.Hosting;

namespace Flow.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        try
        {
            SQLitePCL.Batteries_V2.Init();
            AppPaths.SetDataDir(FileSystem.AppDataDirectory);
        }
        catch
        {
            // Obsłużone bezpiecznie przy inicjalizacji widoku
        }

        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        return builder.Build();
    }
}
