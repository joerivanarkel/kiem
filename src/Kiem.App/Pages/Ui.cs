using Microsoft.Maui.Controls.Shapes;
using Kiem.App.Droid;

namespace Kiem.App.Pages;

/// <summary>The few building blocks and colours every page uses.</summary>
public static class Ui
{
    public const string Title = "Title", Body = "Body", Strong = "Strong";
    public readonly record struct Pair(Color L, Color D);
    static Pair C(string l, string d) => new(Color.FromArgb(l), Color.FromArgb(d));
    public static readonly Pair Bg = C("#fbfdf5", "#0f1f18"), Ink = C("#17301f", "#e9f3e2"), Mute = C("#5a6e60", "#a3b8a9"), Soft = C("#e9f2dc", "#1c3529"),
        Green = C("#2f7d3b", "#9bd86a"), OnGreen = C("#ffffff", "#10261a"), Line = C("#d6e2cb", "#2c4639"), Miss = C("#f2c9b8", "#6b2f22"), OnMiss = C("#6b2413", "#ffd9cc"), Accent = C("#ff5a3c", "#ff7a5e"), Clear = C("#00ffffff", "#00ffffff");

    public static T Paint<T>(this T v, BindableProperty p, Pair c) where T : BindableObject { v.SetAppThemeColor(p, c.L, c.D); return v; }
    public static T In<T>(this T v, int column, int row = 0) where T : View { Grid.SetColumn(v, column); Grid.SetRow(v, row); return v; }
    public static T Says<T>(this T v, string text) where T : View { SemanticProperties.SetDescription(v, text); return v; }
    public static T OnTap<T>(this T v, Action act) where T : View { var g = new TapGestureRecognizer(); g.Tapped += (_, _) => act(); v.GestureRecognizers.Add(g); return v; }

    public static Label Text(string text, double size = 16, string font = Body, Pair? color = null) =>
        new Label { Text = text, FontSize = size, FontFamily = font, VerticalOptions = LayoutOptions.Center }.Paint(Label.TextColorProperty, color ?? Ink);
    public static Label Head(string text, double size = 26) { var l = Text(text, size, Title); SemanticProperties.SetHeadingLevel(l, SemanticHeadingLevel.Level1); return l; }
    public static Label Section(string text) => Text(text, 16, Strong);
    public static Label Small(string text) => Text(text, 14, Body, Mute);
    public static BoxView Rule() => new BoxView { HeightRequest = 1 }.Paint(BoxView.ColorProperty, Line);

    public static Button Button(string text, Action act, bool primary = true)
    {
        var b = new Button { Text = text, FontFamily = Strong, FontSize = 16, CornerRadius = 25, HeightRequest = 50, Padding = new(20, 0) }
            .Paint(VisualElement.BackgroundColorProperty, primary ? Green : Soft).Paint(Microsoft.Maui.Controls.Button.TextColorProperty, primary ? OnGreen : Green);
        b.Clicked += (_, _) => act();
        return b;
    }
    public static Button Chip(string text, bool on, Action act)
    {
        var b = new Button { Text = text, FontFamily = Strong, FontSize = 15, CornerRadius = 22, HeightRequest = 44, MinimumWidthRequest = 40, Padding = new(14, 0), BorderWidth = 1 }
            .Paint(VisualElement.BackgroundColorProperty, on ? Green : Clear).Paint(Microsoft.Maui.Controls.Button.TextColorProperty, on ? OnGreen : Ink).Paint(Microsoft.Maui.Controls.Button.BorderColorProperty, on ? Green : Line);
        b.Clicked += (_, _) => act();
        return b;
    }
    public static FlexLayout Wrap(IEnumerable<View> views)
    {
        var f = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var v in views) { v.Margin = new(0, 0, 8, 8); f.Add(v); }
        return f;
    }
    public static Grid Columns(string widths, params View[] views)
    {
        var g = new Grid { ColumnSpacing = 12, ColumnDefinitions = (ColumnDefinitionCollection)new ColumnDefinitionCollectionTypeConverter().ConvertFromInvariantString(widths)! };
        for (var i = 0; i < views.Length; i++) g.Add(views[i], i);
        return g;
    }
    public static Image Plant(string name, double height) => new() { Source = name + ".png", HeightRequest = height, WidthRequest = height * 92 / 114, Aspect = Aspect.AspectFit };
    public static Border Box(View content, Pair back, double radius = 12, Pair? stroke = null, double width = 0) =>
        new Border { Content = content, StrokeShape = new RoundRectangle { CornerRadius = radius }, StrokeThickness = width }.Paint(VisualElement.BackgroundColorProperty, back).Paint(Border.StrokeProperty, stroke ?? back);

    /// <summary>Vertical bars from 0 to 100 percent. Empty when there is nothing to show.</summary>
    public static Grid Bars(IReadOnlyList<(string Label, int? Percent, string Description)> bars)
    {
        const double height = 80;
        var g = new Grid { ColumnSpacing = 8, RowSpacing = 4, RowDefinitions = { new(height), new(GridLength.Auto) } };
        for (var i = 0; i < bars.Count; i++)
        {
            g.ColumnDefinitions.Add(new(GridLength.Star));
            var (label, percent, description) = bars[i];
            g.Add(new BoxView { CornerRadius = new(5, 5, 0, 0), HeightRequest = Math.Max(3, height * (percent ?? 0) / 100), VerticalOptions = LayoutOptions.End }.Paint(BoxView.ColorProperty, percent is null or 0 ? Line : Green).Says(description), i);
            var l = Small(label); l.HorizontalOptions = LayoutOptions.Center;
            g.Add(l, i, 1);
        }
        return g;
    }
}

/// <summary>A page that redraws itself whenever a habit changes, wherever that happened.</summary>
public abstract class LivePage : ContentPage
{
    bool _visible;
    protected LivePage(bool tab)
    {
        this.Paint(BackgroundColorProperty, Ui.Bg);
        SafeAreaEdges = SafeAreaEdges.Container;
        if (tab) Shell.SetNavBarIsVisible(this, false); else Shell.SetTabBarIsVisible(this, false);
    }
    protected abstract void Draw();
    void OnChanged() => MainThread.BeginInvokeOnMainThread(() => { if (_visible) Draw(); });
    protected override void OnAppearing() { base.OnAppearing(); _visible = true; Garden.Changed += OnChanged; Draw(); }
    protected override void OnDisappearing() { base.OnDisappearing(); _visible = false; Garden.Changed -= OnChanged; }

    protected static void Change(Action<Core.Store> change) => Task.Run(() => Garden.Do(change));
    /// <summary>Replaces the content of a scrolling page without losing the scroll position.</summary>
    protected static void Refill(Layout target, IEnumerable<View> views) { target.Clear(); foreach (var v in views) target.Add(v); }
}
