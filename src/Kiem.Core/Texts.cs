using System.Globalization;

namespace Kiem.Core;

/// <summary>All texts, English and Dutch side by side. The host decides which language is shown.</summary>
public static class Texts
{
    /// <summary>Whether to show Dutch. Asked every time, because the language can change while running.</summary>
    public static Func<bool> IsDutch { get; set; } = () => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl";
    static bool Nl => IsDutch();
    static string P(string en, string nl) => Nl ? nl : en;
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(Nl ? "nl-NL" : "en-GB");

    public static string Today => P("Today", "Vandaag");
    public static string Statistics => P("Statistics", "Statistieken");
    public static string Settings => P("Settings", "Instellingen");
    public static string LongDate(DateOnly d) { var s = d.ToString("dddd d MMMM", Culture); return char.ToUpper(s[0], Culture) + s[1..]; }
    public static string ShortDate(DateOnly d) => d.ToString("d MMMM yyyy", Culture);
    public static string Month(DateOnly d) { var s = d.ToString(d.Year == DateTime.Now.Year ? "MMMM" : "MMMM yyyy", Culture); return char.ToUpper(s[0], Culture) + s[1..]; }
    /// <summary>Monday first.</summary>
    public static string WeekdayLetter(int i) => Culture.DateTimeFormat.GetDayName((DayOfWeek)((i + 1) % 7))[..1].ToUpper(Culture);
    public static string Weekday(int i) => Culture.DateTimeFormat.GetDayName((DayOfWeek)((i + 1) % 7));
    public static string WeekdayShort(int i) => Culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)((i + 1) % 7));

    public static string ToGo(int n) => n == 0 ? P("All done", "Alles gedaan") : P($"{n} to go", $"Nog {n} te gaan");
    public static string NothingToday => P("Nothing planned today", "Niets gepland vandaag");
    public static string EmptyGarden => P("Your garden is still empty", "Je tuin is nog leeg");
    public static string EmptyGardenHint => P("Every habit you add becomes a plant. Check it off and it grows.", "Elke gewoonte die je toevoegt wordt een plant. Vink hem af en hij groeit.");
    public static string PlantFirst => P("Plant your first habit", "Plant je eerste gewoonte");
    public static string Add => P("Add habit", "Gewoonte toevoegen");

    public static string Amount(HabitData h, DateOnly day)
    {
        var goal = h.ScheduleOn(day).Goal;
        return $"{h.EntryOn(day)?.Amount ?? 0} {P("of", "van")} {goal} {h.Habit.Unit}".TrimEnd();
    }
    /// <summary>The line below a habit's name in lists.</summary>
    public static string Subtitle(HabitData h, DateOnly today)
    {
        var plan = h.ScheduleOn(today);
        if (h.IsSkipped(today)) return P("Skipped today", "Vandaag overgeslagen");
        if (h.Habit.Kind == HabitKind.Count) return Amount(h, today);
        if (plan.Kind == ScheduleKind.PerWeek) return P($"{h.DoneInWeek(today)} of {plan.TimesPerWeek} this week", $"{h.DoneInWeek(today)} van {plan.TimesPerWeek} deze week");
        var p = Growth.Calculate(h, today);
        return p.Wilted ? P("Needs you today", "Heeft je vandaag nodig") : p.Streak == 0 ? P("Start today", "Begin vandaag") : Streak(p);
    }
    static string Streak(Progress p) => p.StreakInWeeks ? P($"{p.Streak} week streak", $"{p.Streak} {(p.Streak == 1 ? "week" : "weken")} op rij") : P($"{p.Streak} day streak", $"{p.Streak} {(p.Streak == 1 ? "dag" : "dagen")} op rij");
    public static string StreakUnit(Progress p) => p.StreakInWeeks ? P("week streak", "weken op rij") : P("day streak", "dagen op rij");
    public static string Longest => P("longest", "langste");
    public static string TimesDone => P("times done", "keer gedaan");
    public static string Plan(Schedule s) => s.Kind switch
    {
        ScheduleKind.Daily => P("Every day", "Elke dag"),
        ScheduleKind.PerWeek => P($"{s.TimesPerWeek} times a week", $"{s.TimesPerWeek} keer per week"),
        _ => string.Join(", ", Enumerable.Range(0, 7).Where(i => (s.Days & 1 << i) != 0).Select(WeekdayShort)),
    };
    public static string Stage(Progress p)
    {
        if (p.Wilted) return P("Wilted. One check-off revives it.", "Verwelkt. Eén keer afvinken helpt.");
        if (p.PointsToNextStage is not { } n) return P("A grand old tree", "Een machtige oude boom");
        var points = n == 1 ? P("1 growth point", "Nog 1 groeipunt") : P($"{n} growth points", $"Nog {n} groeipunten");
        return points + (p.Stage + 1) switch
        {
            Growth.Bloom => P(" until it blooms", " tot de bloei"),
            Growth.Tree => P(" until it becomes a tree", " tot het een boom wordt"),
            _ when p.Stage + 2 == Growth.Stages.Length => P(" until it is a grand old tree", " tot het een machtige oude boom is"),
            _ => P(" to the next stage", " tot de volgende fase"),
        };
    }
    public static string DonePerWeek => P("Done per week number", "Gedaan per weeknummer");
    public static string Average(double a, string unit) => P($"On average {a.ToString("0.#", Culture)} {unit} on days you logged something", $"Gemiddeld {a.ToString("0.#", Culture)} {unit} op dagen dat je iets bijhield");
    public static string SkipToday => P("Skip today", "Vandaag overslaan");
    public static string UndoSkip => P("Undo skip", "Toch niet overslaan");
    public static string TapDay => P("Tap a day to correct it", "Tik op een dag om die te corrigeren");
    public static string Done => P("Done", "Gedaan");
    public static string NotDone => P("Not done", "Niet gedaan");
    public static string Skipped => P("Skipped", "Overgeslagen");
    public static string Missed => P("Missed", "Gemist");
    public static string State(DayState s) => s switch { DayState.Done => Done, DayState.Skipped => Skipped, DayState.Missed => Missed, DayState.Partial => P("Partly done", "Deels gedaan"), _ => "" };
    public static string ChangeAmount => P("Change amount", "Aantal wijzigen");
    public static string HowMany => P("How many?", "Hoeveel?");
    public static string Cancel => P("Cancel", "Annuleren");
    public static string Edit => P("Edit", "Wijzig");
    public static string Undo => P("Undo", "Ongedaan maken");
    public static string AddOne => P("Add one", "Eén erbij");

    public static string NewHabit => P("New habit", "Nieuwe gewoonte");
    public static string EditHabit => P("Edit habit", "Gewoonte wijzigen");
    public static string Name => P("Name", "Naam");
    public static string NameHint => P("For example: Read", "Bijvoorbeeld: Lezen");
    /// <summary>The name on a plant's label. A seed keeps its secret.</summary>
    public static string PlantName(HabitData h, DateOnly today) => Growth.Calculate(h, today).Stage == 0 ? P("Mystery seed", "Geheim zaadje") : PlantName(h.Habit.Plant);
    public static string PlantName(string plant) => plant switch
    {
        "fern" => P("Fern", "Varen"),
        "lavender" => P("Lavender", "Lavendel"),
        "tulip" => P("Tulip", "Tulp"),
        "sunflower" => P("Sunflower", "Zonnebloem"),
        "poppy" => P("Poppy", "Klaproos"),
        "daisy" => P("Daisy", "Madeliefje"),
        "star" => P("Starflower", "Sterrenbloem"),
        "lollipop" => P("Lollipop", "Lolly"),
        "pinwheel" => P("Pinwheel", "Molentje"),
        "cloud" => P("Cloudlet", "Wolkje"),
        "lantern" => P("Lantern", "Lampion"),
        "cactus" => P("Cactus", "Cactus"),
        "mushroom" => P("Mushroom", "Paddenstoel"),
        "flytrap" => P("Flytrap", "Vliegenvanger"),
        "strawberry" => P("Strawberry", "Aardbei"),
        _ => throw new ArgumentOutOfRangeException(nameof(plant), plant, "This plant has no name."),
    };
    public static string Seed => P("A mystery seed. Nobody knows what will grow from it, not even the seed.", "Een geheimzinnig zaadje. Niemand weet wat eruit groeit, het zaadje zelf ook niet.");
    public static string Type => P("Type", "Soort");
    public static string Check => P("Done or not", "Wel of niet");
    public static string Count => P("Count", "Aantal");
    public static string Goal => P("Goal per day", "Doel per dag");
    public static string UnitHint => P("Unit, such as glasses", "Eenheid, zoals glazen");
    public static string When => P("When", "Wanneer");
    public static string Daily => P("Every day", "Elke dag");
    public static string Weekdays => P("Weekdays", "Weekdagen");
    public static string PerWeek => P("Per week", "Per week");
    public static string TimesAWeek => P("Times a week", "Keer per week");
    public static string Reminders => P("Reminders", "Herinneringen");
    public static string AddReminder => P("Add reminder", "Herinnering toevoegen");
    public static string Remove => P("Remove", "Verwijderen");
    public static string PlantIt => P("Plant the seed", "Plant het zaadje");
    public static string Save => P("Save", "Opslaan");
    public static string FromToday => P("A new schedule or goal applies from today. Earlier days keep their own.", "Een nieuw schema of doel geldt vanaf vandaag. Eerdere dagen houden hun eigen.");
    public static string NeedsName => P("Give the habit a name.", "Geef de gewoonte een naam.");
    public static string NeedsDay => P("Choose at least one weekday.", "Kies minstens één weekdag.");
    public static string Archive => P("Archive", "Archiveren");
    public static string Restore => P("Restore", "Terugzetten");
    public static string Delete => P("Delete", "Verwijderen");
    public static string DeleteAsk(string n) => P($"Delete {n} and its entire history?", $"{n} en de hele geschiedenis verwijderen?");
    public static string DeleteWarn => P("This cannot be undone. Archiving keeps the history.", "Dit kan niet ongedaan worden gemaakt. Archiveren bewaart de geschiedenis.");
    public static string More => P("More", "Meer");
    public static string Less => P("Less", "Minder");

    public static string Days7 => P("7 days", "7 dagen");
    public static string Days30 => P("30 days", "30 dagen");
    public static string Year => P("Year", "Jaar");
    public static string All => P("All", "Alles");
    public static string OfPlanned => P("of planned habits done", "van de geplande gewoontes gedaan");
    public static string Before(int now, int then) => now == then ? P("Same as the period before", "Gelijk aan de periode ervoor") : now > then ? P($"Up from {then}% the period before", $"Hoger dan de {then}% ervoor") : P($"Down from {then}% the period before", $"Lager dan de {then}% ervoor");
    public static string PerHabit => P("Per habit", "Per gewoonte");
    public static string PerWeekday => P("Per weekday", "Per weekdag");
    public static string Hardest(int i) => P($"{Weekday(i)} is your hardest day.", $"{char.ToUpper(Weekday(i)[0])}{Weekday(i)[1..]} is je lastigste dag.");
    public static string NoStats => P("Numbers appear once you have checked off a habit.", "Cijfers verschijnen zodra je een gewoonte hebt afgevinkt.");

    public static string Language => P("Language", "Taal");
    public static string LanguageNow => P("English", "Nederlands");
    public static string EveningSnooze => P("Evening snooze", "Uitstel tot de avond");
    public static string Notifications => P("Notifications", "Meldingen");
    public static string On => P("On", "Aan");
    public static string Off => P("Off", "Uit");
    public static string Manage => P("Order and archive", "Volgorde en archief");
    public static string Archived => P("Archived", "Gearchiveerd");
    public static string BackupTitle => P("Backup", "Back-up");
    public static string LastExport(DateOnly? d, bool browser) => (browser ? P("Your data is only in this browser. ", "Je gegevens staan alleen in deze browser. ") : P("Your data is only on this phone. ", "Je gegevens staan alleen op deze telefoon. ")) + (d is { } x ? P($"Last export: {ShortDate(x)}.", $"Laatste export: {ShortDate(x)}.") : P("Never exported.", "Nog nooit geëxporteerd."));
    public static string Export => P("Export to a file", "Exporteren naar bestand");
    public static string Import => P("Import from a file", "Importeren uit bestand");
    public static string ImportAsk => P("Replace everything?", "Alles vervangen?");
    public static string ImportWhat(BackupFile f) => P($"This backup from {ShortDate(DateOnly.FromDateTime(f.Exported))} holds {f.Habits.Count} habits and {f.EntryCount} logged days. It replaces everything now in Kiem.", $"Deze back-up van {ShortDate(DateOnly.FromDateTime(f.Exported))} bevat {f.Habits.Count} gewoontes en {f.EntryCount} bijgehouden dagen. Alles wat nu in Kiem staat wordt vervangen.");
    public static string Replace => P("Replace", "Vervangen");
    public static string ImportBad => P("This file is not a usable Kiem backup. Nothing was changed.", "Dit bestand is geen bruikbare Kiem-back-up. Er is niets gewijzigd.");
    public static string Imported => P("Backup restored", "Back-up teruggezet");
    public static string Exported => P("Backup saved", "Back-up opgeslagen");
    public static string ExportBad => P("The backup could not be saved.", "De back-up kon niet worden opgeslagen.");

    public static string Snooze => P("Snooze", "Uitstellen");
    public static string RemindIn => P("Remind me again in", "Herinner me weer over");
    public static string Choice(SnoozeChoice c) => c switch { SnoozeChoice.Minutes15 => "15 min", SnoozeChoice.Hour => P("1 hour", "1 uur"), _ => P("Evening", "Vanavond") };
    public static string TimeFor => P("Time for your habit", "Tijd voor je gewoonte");
    public static string Back => P("Back", "Terug");
    public static string Ok => "OK";
    public static string Failed => P("Something went wrong. Your data is safe; reload to continue.", "Er ging iets mis. Je gegevens zijn veilig; herlaad om verder te gaan.");
    public static string NoSpace => P("This could not be saved. The browser may be out of storage.", "Dit kon niet worden opgeslagen. Misschien is de opslag van de browser vol.");
    public static string DamagedData => P("The saved data in this browser could not be read. A copy was kept and Kiem starts empty. You can restore a backup in Settings.", "De gegevens in deze browser konden niet worden gelezen. Er is een kopie bewaard en Kiem begint leeg. Zet bij Instellingen een back-up terug.");
    public static string ChooseHabit => P("Choose a habit", "Kies een gewoonte");
}
