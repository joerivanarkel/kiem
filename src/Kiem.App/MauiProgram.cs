using Kiem.App.Droid;
using Kiem.UI;
using Kiem.UI.Services;
using Microsoft.AspNetCore.Components.WebView.Maui;

namespace Kiem.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddMauiBlazorWebView();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif
        builder.Services.AddKiemUi().AddSingleton<IGarden, PhoneGarden>().AddSingleton<IDevice, Phone>();
        return builder.Build();
    }
}

public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? state) => new(new MainPage()) { Title = "Kiem" };
}

/// <summary>The whole UI is the shared Blazor app from Kiem.UI, the same as the website.</summary>
public sealed class MainPage : ContentPage
{
    public MainPage()
    {
        // Keeps the pages clear of the status bar, the navigation bar and the keyboard.
        SafeAreaEdges = SafeAreaEdges.All;
        var pages = new BlazorWebView { HostPage = "wwwroot/index.html", RootComponents = { new RootComponent { Selector = "#app", ComponentType = typeof(Routes) } } };
        foreach (var v in new VisualElement[] { this, pages }) v.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#fbfdf5"), Color.FromArgb("#0f1f18"));
        Content = pages;
    }
}
