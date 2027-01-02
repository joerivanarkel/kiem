using Bunit;
using Kiem.Core;
using static Kiem.UI.Tests.Clicks;

namespace Kiem.UI.Tests;

public sealed class TodayTests : UiTest
{
    [Fact] public void Empty_garden_leads_to_a_new_habit() { var ui = Open(""); ui.Shows("Your garden is still empty"); ui.Press("Plant your first habit"); Eventually(() => Assert.Equal("new", At)); }
    [Fact] public void Checking_grows_the_plant_and_undo_shrinks_it()
    {
        var id = Garden.Add("Read"); var ui = Open("");
        ui.Shows("1 to go"); Assert.Equal("Read", ui.Find(".bed figcaption").TextContent); Assert.Contains("plant_seed_0", ui.Find(".bed img").GetAttribute("src"));
        ui.Tap(".check");
        ui.Shows("All done"); ui.Shows("1 day streak"); Assert.Contains("plant_fern_1", ui.Find(".bed img").GetAttribute("src")); Assert.True(Store.Get(id)!.IsDone(Today));
        ui.Tap(".check");
        ui.Shows("1 to go"); Assert.False(Store.Get(id)!.IsDone(Today));
    }
    [Fact] public void Counting_goes_one_at_a_time() { Garden.Add("Water", new() { Goal = 2 }, HabitKind.Count); var ui = Open(""); ui.Shows("0 of 2 glasses"); ui.Press("+1"); ui.Shows("1 of 2 glasses"); ui.Press("+1"); ui.Shows("✓"); }
    [Fact] public void Only_todays_habits_are_listed() { Garden.Add("Sport", new() { Kind = ScheduleKind.Weekdays, Days = 1 }); var ui = Open(""); ui.Shows("Nothing planned today"); Assert.Single(ui.FindAll(".bed img")); }
    [Fact] public void Changes_from_a_widget_show_up() { var id = Garden.Add("Read"); var ui = Open(""); Garden.Do(s => s.Tap(id, Today)); ui.Shows("All done"); }
    [Fact] public void A_new_day_shows_up() { var id = Garden.Add("Read"); Store.Tap(id, Today); var ui = Open(""); ui.Shows("All done"); Garden.Today = Today.AddDays(1); Garden.Do(_ => { }); ui.Shows("Thursday 31 December"); ui.Shows("1 to go"); }
    [Fact] public void Tells_when_saving_fails() { Garden.Add("Read"); var ui = Open(""); Garden.Full = true; ui.Tap(".check"); ui.Shows(Texts.NoSpace); ui.Press("OK"); ui.Hides(Texts.NoSpace); ui.Shows("1 to go"); }
    [Fact] public void Opens_a_habit() { var id = Garden.Add("Read"); var ui = Open(""); ui.Tap(".open"); Eventually(() => Assert.Equal($"habit/{id}", At)); }
}

public sealed class HabitTests : UiTest
{
    [Fact] public void Shows_numbers_and_calendar()
    {
        var id = Garden.Add("Read", daysAgo: 5, times: new TimeOnly(9, 30));
        foreach (var d in new[] { 0, 1, 2, 4 }) Store.Tap(id, Today.AddDays(-d));
        var ui = Open($"habit/{id}");
        Assert.Equal(["3", "3", "4"], ui.FindAll(".numbers b").Select(b => b.TextContent));
        Assert.Equal(31, ui.FindAll(".day").Count); Assert.Equal(4, ui.FindAll(".day.done").Count); Assert.Equal(2, ui.FindAll(".day.missed").Count);
        Assert.Contains("grid-column:2", ui.Find(".day").GetAttribute("style")); // 1 December 2026 is a Tuesday
        Assert.Equal(8, ui.FindAll(".bars div").Count); ui.Shows("09:30");
        Assert.True(ui.FindAll(".day")[30].HasAttribute("disabled"));
    }
    [Fact] public void Corrects_a_day()
    {
        var id = Garden.Add("Read", daysAgo: 3); var day = Today.AddDays(-1); var ui = Open($"habit/{id}");
        void Pick(string what) { ui.Tap(".day", day.Day - 1); ui.Press(what); }
        Pick("Done"); Eventually(() => Assert.True(Store.Get(id)!.IsDone(day)));
        Pick("Skipped"); Eventually(() => Assert.True(Store.Get(id)!.IsSkipped(day)));
        Pick("Not done"); Eventually(() => Assert.Null(Store.Get(id)!.EntryOn(day)));
        Pick("Cancel"); Assert.Null(Store.Get(id)!.EntryOn(day));
    }
    [Fact] public void Corrects_an_amount()
    {
        var id = Garden.Add("Water", new() { Goal = 8 }, HabitKind.Count); var ui = Open($"habit/{id}");
        ui.Tap(".day.today"); ui.Press("Change amount");
        ui.Type("dialog input", "5"); ui.Press("Save");
        Eventually(() => Assert.Equal(5, Store.Get(id)!.EntryOn(Today)!.Amount)); ui.Shows("On average 5 glasses");
    }
    [Fact] public void Skips_today_and_back() { var id = Garden.Add("Read"); var ui = Open($"habit/{id}"); ui.Press("Skip today"); ui.Press("Undo skip"); ui.Shows("Skip today"); Assert.False(Store.Get(id)!.IsSkipped(Today)); }
    [Fact] public void Browses_months() { var id = Garden.Add("Read"); var ui = Open($"habit/{id}"); ui.Press("November"); Assert.Equal(30, ui.FindAll(".day").Count); ui.Press("December"); Assert.Equal(31, ui.FindAll(".day").Count); }
    [Fact] public void Another_year_is_named() { Garden.Today = new(2027, 1, 2); var id = Garden.Add("Read"); var ui = Open($"habit/{id}"); Assert.Equal("January", ui.Find(".calendar").ParentElement!.QuerySelector("h3")!.TextContent); ui.Press("December 2026"); ui.Shows("December 2026"); ui.Press("January"); ui.Hides("December 2026"); }
    [Fact] public void Unknown_habit_goes_home() { Open("habit/99"); Eventually(() => Assert.Equal("", At)); }
}

public sealed class EditTests : UiTest
{
    [Fact] public void Plants_a_habit_with_everything()
    {
        Garden.Add("Other"); var ui = Open("new");
        ui.Press("Plant the seed"); ui.Shows("Give the habit a name."); ui.Press("OK");
        ui.Type("input", " Water ");
        ui.Shows("mystery seed"); ui.Press("Count"); ui.Press("Goal per day: Less"); ui.Type("input", "cups", 1);
        ui.Press("Weekdays"); ui.Press("Monday"); ui.Press("Sunday");
        ui.Press("Add reminder"); ui.Press("Add reminder"); ui.Pick("07:15");
        ui.Press("Plant the seed");
        Eventually(() => Assert.Equal("", At));
        var h = Store.All()[1]; var plan = h.ScheduleOn(Today);
        Assert.Equal(("Water", "cups", HabitKind.Count), (h.Habit.Name, h.Habit.Unit, h.Habit.Kind));
        Assert.Contains(h.Habit.Plant, Plants.All); Assert.NotEqual(Store.All()[0].Habit.Plant, h.Habit.Plant);
        Assert.Equal((ScheduleKind.Weekdays, 0b0111110, 7), (plan.Kind, plan.Days, plan.Goal));
        Assert.Equal([new(7, 15), new(13, 0)], h.Reminders.Select(r => r.Time));
        Assert.Equal(["ask"], Phone.Calls);
    }
    [Fact] public void Weekday_buttons_have_their_own_letters() { var ui = Open("new"); ui.Press("Weekdays"); Assert.Equal("MTWTFSS", string.Concat(ui.FindAll(".week button").Select(b => b.TextContent))); }
    [Fact] public void Needs_a_weekday() { var ui = Open("new"); ui.Type("input", "x"); ui.Press("Weekdays"); foreach (var i in Enumerable.Range(0, 7)) ui.Press(Texts.Weekday(i)); ui.Press("Plant the seed"); ui.Shows("Choose at least one weekday."); Assert.Empty(Store.All()); }
    [Fact] public void Changes_a_habit()
    {
        var id = Garden.Add("Read", new() { Kind = ScheduleKind.PerWeek }, times: new TimeOnly(9, 0)); var ui = Open($"habit/{id}/edit");
        ui.Press("Times a week: More"); ui.Press("Remove"); ui.Type("input", "Books"); ui.Hides("mystery seed"); ui.Press("Save");
        Eventually(() => Assert.Equal($"habit/{id}", At));
        var h = Store.Get(id)!; Assert.Equal(("Books", "fern", 4, 0), (h.Habit.Name, h.Habit.Plant, h.ScheduleOn(Today).TimesPerWeek, h.Reminders.Count));
    }
    [Fact] public void Browser_hides_reminders_but_keeps_them() { Phone.IsBrowser = true; var id = Garden.Add("Read", times: new TimeOnly(9, 0)); var ui = Open($"habit/{id}/edit"); ui.Hides("Reminders"); ui.Press("Save"); Eventually(() => Assert.Equal($"habit/{id}", At)); Assert.Single(Store.Get(id)!.Reminders); }
    [Fact] public void Archives() { var id = Garden.Add("Read"); var ui = Open($"habit/{id}/edit"); ui.Press("Archive"); Eventually(() => Assert.Equal("", At)); Assert.True(Store.Get(id)!.Habit.Archived); }
    [Fact] public void Deletes_only_after_confirming()
    {
        var id = Garden.Add("Read"); var ui = Open($"habit/{id}/edit");
        ui.Press("Delete"); ui.Shows("Delete Read and its entire history?"); ui.Press("Cancel"); Assert.NotNull(Store.Get(id));
        ui.Hides("entire history"); ui.Press("Delete"); ui.Shows("entire history"); ui.Press("Delete"); Eventually(() => Assert.Null(Store.Get(id)));
    }
}

public sealed class StatsTests : UiTest
{
    [Fact] public void Nothing_yet() { var ui = Open("stats"); ui.Shows("Numbers appear once"); }
    [Fact] public void Shows_percentages()
    {
        var id = Garden.Add("Read", daysAgo: 19);
        for (var d = 0; d < 20; d++) if (Today.AddDays(-d).WeekIndex() != 0) Store.Tap(id, Today.AddDays(-d));
        var ui = Open("stats");
        Assert.Equal("85%", ui.Find(".huge").TextContent); ui.Shows("Monday is your hardest day."); Assert.Contains("width:85%", ui.Find(".rate i i").GetAttribute("style"));
        ui.Press("7 days"); Assert.Equal("86%", ui.Find(".huge").TextContent); ui.Shows("the period before");
        ui.Tap(".rate"); Eventually(() => Assert.Equal($"habit/{id}", At));
    }
}

public sealed class SettingsTests : UiTest
{
    [Fact] public void Phone_opens_system_settings() { var ui = Open("settings"); ui.Tap("button.row", 0); ui.Tap("button.row", 1); Assert.Equal(["language", "notifications"], Phone.Calls); ui.Shows("Kiem 9.9"); }
    [Fact] public void Changes_the_evening() { var ui = Open("settings"); ui.Pick("21:30"); Eventually(() => Assert.Equal(new(21, 30), Store.Evening)); }
    [Fact] public void Browser_switches_language() { Phone.IsBrowser = true; Texts.IsDutch = () => Store.Setting("language") == "nl"; var ui = Open("settings"); ui.Press("Nederlands"); ui.Shows("Instellingen"); ui.Shows("Vandaag"); ui.Press("English"); ui.Shows("Settings"); }
    [Fact] public void Exports_then_imports()
    {
        var id = Garden.Add("Read"); Store.Tap(id, Today); var ui = Open("settings"); ui.Shows("Never exported.");
        ui.Press("Export to a file"); ui.Shows("Backup saved"); ui.Press("OK"); ui.Shows("Last export:");
        Garden.Do(s => s.Delete(id));
        ui.Upload(Phone.Saved!);
        ui.Shows("holds 1 habits and 1 logged days"); ui.Press("Replace"); ui.Shows("Backup restored"); Assert.True(Store.Get(id)!.IsDone(Today));
    }
    [Fact] public void Cancelled_export_is_not_remembered() { Phone.CancelSave = true; var ui = Open("settings"); ui.Press("Export to a file"); ui.Shows("Never exported."); Assert.Null(Store.LastExport); }
    [Fact] public void Refuses_a_wrong_file() { Garden.Add("Read"); var ui = Open("settings"); ui.Upload("hello"); ui.Shows("not a usable Kiem backup"); Assert.Single(Store.All()); }
    [Fact] public void Reorders_and_restores()
    {
        long a = Garden.Add("A"), b = Garden.Add("B"), c = Garden.Add("C"); Store.Archive(c, true); var ui = Open("manage");
        ui.Press("A: ↓"); Eventually(() => Assert.Equal([b, a, c], Store.All().Select(h => h.Habit.Id)));
        ui.Press("Restore"); Eventually(() => Assert.False(Store.Get(c)!.Habit.Archived)); ui.Press("Back"); Eventually(() => Assert.Equal("settings", At));
    }
}

public sealed class LayoutTests : UiTest
{
    [Fact] public void Tabs_lead_everywhere() { var ui = Open(""); ui.Press("Statistics"); Eventually(() => Assert.Equal("stats", At)); ui.Press("Settings"); Eventually(() => Assert.Equal("settings", At)); ui.Press("Today"); Eventually(() => Assert.Equal("", At)); }
    [Fact] public void Tabs_hide_on_inner_pages() { var ui = Open("new"); Assert.Empty(ui.FindAll("nav")); }
    [Fact] public void Notification_opens_its_habit() { var id = Garden.Add("Read"); Phone.Habit = id; var ui = Open(""); Eventually(() => Assert.Equal($"habit/{id}", At)); ui.Press("Back"); Phone.Tap(id); Eventually(() => Assert.Equal($"habit/{id}", At)); }
    [Fact] public void Notification_of_a_deleted_habit_is_ignored() { var ui = Open(""); Phone.Tap(7); Eventually(() => Assert.Equal("", At)); }
    [Fact] public void Unknown_address_goes_home() { Open("nonsense/1"); Eventually(() => Assert.Equal("", At)); }
    [Fact] public void Leaving_the_page_closes_a_question() { var id = Garden.Add("Read"); var ui = Open($"habit/{id}/edit"); ui.Press("Delete"); ui.Shows("entire history"); Nav.NavigateTo(""); ui.Hides("entire history"); Assert.NotNull(Store.Get(id)); }
    [Fact] public void Every_drawing_exists()
    {
        var folder = Path.Combine(Root(), "src/Kiem.UI/wwwroot/plants");
        foreach (var p in Plants.All) for (var stage = 0; stage < Growth.Stages.Length; stage++) foreach (var wilted in new[] { false, true }) Assert.True(File.Exists(Path.Combine(folder, Plants.Image(p, stage, wilted) + ".svg")));
    }
    static string Root() { var d = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(d, "src/Kiem.UI"))) d = Path.GetDirectoryName(d)!; return d; }
}
