using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kiem.Core;

public sealed record BackupHabit(Habit Habit, List<Schedule> Schedules, List<TimeOnly> Reminders, List<Entry> Entries);
public sealed record BackupFile(string App, int Version, DateTime Exported, TimeOnly Evening, List<BackupHabit> Habits)
{
    public int EntryCount => Habits.Sum(h => h.Entries.Count);
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(BackupFile))]
partial class BackupJson : JsonSerializerContext;

public static class Backup
{
    public const int Version = 1;

    public static string Export(Store store, DateTime now) => JsonSerializer.Serialize(
        new BackupFile("Kiem", Version, now, store.Evening, store.All().ConvertAll(h => new BackupHabit(h.Habit, [.. h.Schedules], [.. h.Reminders.Select(r => r.Time)], [.. h.Entries.Values.OrderBy(e => e.Day)]))),
        BackupJson.Default.BackupFile);

    /// <summary>Reads and checks a file without changing anything.</summary>
    /// <exception cref="FormatException">The file is not a usable Kiem backup.</exception>
    public static BackupFile Read(string json)
    {
        BackupFile? file;
        try { file = JsonSerializer.Deserialize(json, BackupJson.Default.BackupFile); }
        catch (JsonException e) { throw new FormatException("Not a Kiem backup.", e); }
        if (file is not { App: "Kiem", Habits: not null }) throw new FormatException("Not a Kiem backup.");
        if (file.Version > Version) throw new FormatException("Made by a newer version of Kiem.");
        foreach (var h in file.Habits)
            if (h is not { Habit.Id: > 0, Schedules.Count: > 0, Entries: not null, Reminders: not null } || string.IsNullOrWhiteSpace(h.Habit.Name) || !Plants.All.Contains(h.Habit.Plant)
                || h.Schedules.Any(s => s.Goal < 1 || s.TimesPerWeek is < 1 or > 7 || (s.Days & 127) == 0) || h.Entries.DistinctBy(e => e.Day).Count() != h.Entries.Count)
                throw new FormatException("The backup is damaged.");
        if (file.Habits.DistinctBy(h => h.Habit.Id).Count() != file.Habits.Count) throw new FormatException("The backup is damaged.");
        return file;
    }

    public static void Import(Store store, BackupFile file) => store.Replace(
        file.Habits.Select(h => new HabitData(h.Habit, h.Schedules, h.Reminders.Select(t => new Reminder { Time = t }), h.Entries)), file.Evening);
}
