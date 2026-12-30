using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;

namespace Kiem.App.Droid;

[Application]
public sealed class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

[Activity(Name = "app.kiem.MainActivity", Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTask, Exported = true,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public sealed class MainActivity : MauiAppCompatActivity
{
    const int SaveRequest = 71;
    static TaskCompletionSource<Android.Net.Uri?>? _save;

    /// <summary>Habit to open, set by a tapped notification and picked up by the Today page.</summary>
    public static long OpenHabit { get; set; }
    public static event Action? OpenRequested;

    protected override void OnCreate(Bundle? state) {
        if (state is null) Read(Intent);
        FollowTheme();
        base.OnCreate(state);
        // MAUI paints the area behind the status bar in the primary colour; Kiem wants one calm background.
        Window!.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(new Android.Graphics.Color(GetColor(Resource.Color.k_bg))));
        Window.DecorView.ViewTreeObserver!.GlobalLayout += (_, _) => PaintBars(Window.DecorView);
    }
    void PaintBars(Android.Views.View view)
    {
        if (view is Google.Android.Material.AppBar.AppBarLayout bar)
        {
            var color = GetColor(Resource.Color.k_bg);
            if ((bar.Background as Android.Graphics.Drawables.ColorDrawable)?.Color.ToArgb() != color) bar.SetBackgroundColor(new Android.Graphics.Color(color));
        }
        else if (view is Android.Views.ViewGroup group) for (var i = 0; i < group.ChildCount; i++) PaintBars(group.GetChildAt(i)!);
    }
    protected override void OnNewIntent(Intent? intent) { base.OnNewIntent(intent); Read(intent); if (OpenHabit != 0) OpenRequested?.Invoke(); }
    static void Read(Intent? intent) => OpenHabit = intent?.GetLongExtra(Receiver.HabitKey, 0) ?? 0;

    /// <summary>A widget may have started this process hours ago, when the phone was still in light mode. MAUI only looks once.</summary>
    static void FollowTheme() => ((IApplication?)Microsoft.Maui.Controls.Application.Current)?.ThemeChanged();

    protected override void OnResume()
    {
        base.OnResume();
        FollowTheme();
        Task.Run(Garden.Refresh);
    }

    /// <summary>Lets the user pick where to save, then writes the text. False when cancelled.</summary>
    public static async Task<bool> SaveText(string name, string text)
    {
        _save = new();
        var activity = Platform.CurrentActivity!;
        activity.StartActivityForResult(new Intent(Intent.ActionCreateDocument).AddCategory(Intent.CategoryOpenable)!.SetType("application/json")!.PutExtra(Intent.ExtraTitle, name), SaveRequest);
        if (await _save.Task is not { } uri) return false;
        await using var stream = activity.ContentResolver!.OpenOutputStream(uri, "wt") ?? throw new IOException();
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync(text);
        return true;
    }
    protected override void OnActivityResult(int request, Result result, Intent? data)
    {
        base.OnActivityResult(request, result, data);
        if (request == SaveRequest) _save?.TrySetResult(result == Result.Ok ? data?.Data : null);
    }
}
