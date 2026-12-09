using Flow.Infrastructure;
using Flow.Infrastructure.Data;
using Microsoft.Maui.Hosting;

namespace Flow.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        AppPaths.SetDataDir(FileSystem.AppDataDirectory);
        DatabaseInitializer.Initialize();

        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        return builder.Build();
    }
}
