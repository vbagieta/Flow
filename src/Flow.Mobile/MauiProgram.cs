using Flow.Infrastructure;
using Microsoft.Maui.Handlers;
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

        // Usuwamy domyślną dolną kreskę Androida z pól Entry i Picker (mamy własne czyste obramowania)
        EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
        {
#if ANDROID
            handler.PlatformView.Background = null;
            handler.PlatformView.SetPadding(4, 0, 4, 0);
#endif
        });

        PickerHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
        {
#if ANDROID
            handler.PlatformView.Background = null;
#endif
        });

        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        return builder.Build();
    }
}
