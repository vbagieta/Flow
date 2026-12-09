using Android.App;
using Android.Content.PM;
using Android.OS;

namespace Flow.Mobile;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        try
        {
            if (Window != null)
            {
#pragma warning disable CA1422
                Window.SetStatusBarColor(Android.Graphics.Color.ParseColor("#09090B"));
                Window.SetNavigationBarColor(Android.Graphics.Color.ParseColor("#09090B"));
#pragma warning restore CA1422
            }
        }
        catch
        {
            // Ignorujemy na nowszych wersjach Androida z wymuszonym edge-to-edge
        }
    }
}
