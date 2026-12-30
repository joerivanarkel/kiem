using Kiem.Core;
using Kiem.Sqlite;
namespace Kiem.Core.Tests;

/// <summary>The Android app's storage.</summary>
public sealed class SqliteStoreTests : StoreTests, IDisposable
{
    readonly string _path;
    public SqliteStoreTests() : this(Path.GetTempFileName()) { }
    SqliteStoreTests(string path) : base(new SqliteStore(path)) => _path = path;
    public void Dispose() { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(_path); }

    [Fact] public async Task Parallel_taps_are_all_counted()
    {
        var id = Water(50);
        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => _s.Tap(id, Day))));
        Assert.Equal(20, Amount(id));
    }
}

/// <summary>The website's storage.</summary>
public sealed class JsonStoreTests : StoreTests
{
    readonly Box _box;
    sealed class Box { public string? Text, Damaged; public bool Full; public JsonStore Open() => new(() => Text, t => { if (Full) throw new IOException(); Text = t; }, t => Damaged = t); }
    public JsonStoreTests() : this(new Box()) { }
    JsonStoreTests(Box box) : base(box.Open()) => _box = box;

    [Fact] public void Survives_a_reload() { var id = Water(); _s.Tap(id, Day); _s.Evening = new(21, 0); var again = _box.Open(); Assert.Equal((1, new TimeOnly(21, 0)), (again.Get(id)!.EntryOn(Day)!.Amount, again.Evening)); }
    [Fact] public void Two_tabs_keep_each_others_changes() { var id = Water(); var tab = _box.Open(); tab.Tap(id, Day); _s.Tap(id, Day); tab.Tap(id, Day); Assert.Equal(3, Amount(id)); }
    [Fact] public void Full_storage_changes_nothing() { var id = Water(); _box.Full = true; Assert.Throws<IOException>(() => _s.Tap(id, Day)); Assert.Equal(0, Amount(id)); }
    [Theory, InlineData("oops"), InlineData("{}"), InlineData("""{"habits":[{"habit":{"id":1}}],"snoozes":[],"settings":{},"lastId":1}""")]
    public void Damaged_data_is_kept_aside(string text) { _box.Text = text; var s = _box.Open(); Assert.Empty(s.All()); Assert.Equal(text, _box.Damaged); s.Save(new() { Name = "x" }, new(), [], Day); Assert.Single(s.All()); }
}

public abstract class StoreTests(Store store)
{
    protected static readonly DateOnly Day = new(2026, 12, 27);
    protected readonly Store _s = store;
    protected long Water(int goal = 3) => _s.Save(new() { Name = "Water", Kind = HabitKind.Count, Unit = "glasses" }, new() { Goal = goal }, [new(10, 0), new(18, 0)], Day);
    protected int Amount(long id) => _s.Get(id)!.EntryOn(Day)?.Amount ?? 0;

    [Fact] public void Tap_counts_up_then_undoes()
    {
        var id = Water();
        for (var i = 1; i < 4; i++) { _s.Tap(id, Day); Assert.Equal(i, Amount(id)); }
        _s.Tap(id, Day); Assert.Equal(2, Amount(id));
    }
    [Fact] public void Notification_button_never_undoes() { var id = Water(1); _s.Advance(id, Day); _s.Advance(id, Day); Assert.Equal(1, Amount(id)); }
    [Fact] public void Skip_and_unskip() { var id = Water(); _s.Skip(id, Day); Assert.True(_s.Get(id)!.IsSkipped(Day)); _s.Tap(id, Day); Assert.False(_s.Get(id)!.IsSkipped(Day)); }
    [Fact] public void New_goal_applies_from_today()
    {
        var id = Water(); var h = _s.Get(id)!; var later = Day.AddDays(5);
        _s.Save(h.Habit, h.ScheduleOn(Day) with { Goal = 8 }, [], later);
        h = _s.Get(id)!;
        Assert.Equal((3, 8), (h.ScheduleOn(later.AddDays(-1)).Goal, h.ScheduleOn(later).Goal)); Assert.Empty(h.Reminders);
        _s.Save(h.Habit with { Name = "Tea" }, h.ScheduleOn(later), [], later.AddDays(1));
        Assert.Equal(2, _s.Get(id)!.Schedules.Count);
    }
    [Fact] public void Finishing_clears_a_snooze() { var id = Water(1); _s.SetSnooze(id, DateTime.Now); _s.Advance(id, Day); Assert.Empty(_s.Snoozes()); }
    [Fact] public void Delete_removes_history() { var id = Water(); _s.Tap(id, Day); _s.Delete(id); Assert.Empty(_s.All()); }
    [Fact] public void Reorders() { long a = Water(), b = Water(); _s.Reorder([b, a]); Assert.Equal([b, a], _s.All().Select(h => h.Habit.Id)); }
    [Fact] public void Backup_restores_everything()
    {
        var id = Water(); _s.Tap(id, Day); _s.Skip(Water(), Day.AddDays(-1)); _s.Archive(id, true); _s.Evening = new(21, 15);
        var json = Backup.Export(_s, new(2026, 12, 27, 12, 0, 0));
        foreach (var h in _s.All()) _s.Delete(h.Habit.Id);
        _s.Evening = new(19, 0);
        Backup.Import(_s, Backup.Read(json));
        Assert.Equal(json, Backup.Export(_s, new(2026, 12, 27, 12, 0, 0)));
    }
    [Theory, InlineData("hello"), InlineData("{}"), InlineData("""{"app":"Kiem","version":99,"habits":[]}"""), InlineData("""{"app":"Kiem","version":1,"habits":[{"habit":{"id":1,"name":"x"},"schedules":[],"reminders":[],"entries":[]}]}""")]
    public void Bad_backup_is_refused(string json) => Assert.Throws<FormatException>(() => Backup.Read(json));
}
