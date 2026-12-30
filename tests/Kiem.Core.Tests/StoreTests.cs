using Kiem.Core;
namespace Kiem.Core.Tests;

public sealed class StoreTests : IDisposable
{
    static readonly DateOnly Day = new(2026, 12, 27);
    readonly string _path = Path.GetTempFileName();
    readonly Store _s;
    public StoreTests() => _s = new(_path);
    public void Dispose() { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(_path); }
    long Water(int goal = 3) => _s.Save(new() { Name = "Water", Kind = HabitKind.Count, Unit = "glasses" }, new() { Goal = goal }, [new(10, 0), new(18, 0)], Day);
    int Amount(long id) => _s.Get(id)!.EntryOn(Day)?.Amount ?? 0;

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
    [Fact] public async Task Parallel_taps_are_all_counted()
    {
        var id = Water(50);
        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => _s.Tap(id, Day))));
        Assert.Equal(20, Amount(id));
    }
}
