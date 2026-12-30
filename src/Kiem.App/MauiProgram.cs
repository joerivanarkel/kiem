using Kiem.App.Pages;

namespace Kiem.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().ConfigureFonts(f => f
        .AddFont("Gabarito-Bold.ttf", Ui.Title).AddFont("Figtree-Regular.ttf", Ui.Body).AddFont("Figtree-SemiBold.ttf", Ui.Strong)).Build();
}

public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? state) => new(new AppShell());
}

public sealed class AppShell : Shell
{
    public AppShell()
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;
        this.SetAppThemeColor(BackgroundColorProperty, Ui.Bg.L, Ui.Bg.D);
        this.SetAppThemeColor(ForegroundColorProperty, Ui.Green.L, Ui.Green.D);
        this.SetAppThemeColor(TitleColorProperty, Ui.Ink.L, Ui.Ink.D);
        this.SetAppThemeColor(TabBarBackgroundColorProperty, Ui.Bg.L, Ui.Bg.D);
        this.SetAppThemeColor(TabBarForegroundColorProperty, Ui.Green.L, Ui.Green.D);
        this.SetAppThemeColor(TabBarTitleColorProperty, Ui.Green.L, Ui.Green.D);
        this.SetAppThemeColor(TabBarUnselectedColorProperty, Ui.Mute.L, Ui.Mute.D);
        Items.Add(new TabBar { Items = { Tab<TodayPage>(Texts.Today, "tab_today.png"), Tab<StatsPage>(Texts.Statistics, "tab_stats.png"), Tab<SettingsPage>(Texts.Settings, "tab_settings.png") } });
    }
    static ShellContent Tab<T>(string title, string icon) where T : Page, new() => new() { Title = title, Icon = icon, ContentTemplate = new DataTemplate(() => new T()) };
}
