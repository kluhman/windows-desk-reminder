using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeskReminder.Models;

public class AppSettings
{
    public TimeOnly ActiveStart { get; set; } = new TimeOnly(8, 0);
    public TimeOnly ActiveEnd { get; set; } = new TimeOnly(17, 0);
    public int SittingMinutes { get; set; } = 60;
    public int StandingMinutes { get; set; } = 30;
    public bool StartWithWindows { get; set; } = true;
    public bool PausedUntilTomorrow { get; set; } = false;
    public DateTime? PausedDate { get; set; } = null;
    public DeskState StartingPosition { get; set; } = DeskState.Sitting;
    public HashSet<DayOfWeek> ActiveDays { get; set; } = new HashSet<DayOfWeek>
    {
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday
    };

    // -------------------------------------------------------
    private static readonly string ConfigDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DeskReminder");

    private static readonly string ConfigPath =
        Path.Combine(ConfigDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new TimeOnlyJsonConverter() }
    };

    public static AppSettings Load()
    {
        if (!File.Exists(ConfigPath))
            return new AppSettings();

        try
        {
            var json = File.ReadAllText(ConfigPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(ConfigDir);
        var json = JsonSerializer.Serialize(this, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }

    /// <summary>Returns true when the current time falls inside the active window.</summary>
    public bool IsActiveNow()
    {
        // Handle pause-until-tomorrow
        if (PausedUntilTomorrow && PausedDate.HasValue && PausedDate.Value.Date == DateTime.Today)
            return false;

        // Check if today is an active day
        if (!ActiveDays.Contains(DateTime.Now.DayOfWeek))
            return false;

        var now = TimeOnly.FromDateTime(DateTime.Now);

        if (ActiveStart <= ActiveEnd)
            return now >= ActiveStart && now < ActiveEnd;

        // Overnight range (e.g. 22:00 – 06:00)
        return now >= ActiveStart || now < ActiveEnd;
    }
}

/// <summary>Converts System.TimeOnly to/from "HH:mm" JSON strings.</summary>
public class TimeOnlyJsonConverter : JsonConverter<TimeOnly>
{
    public override TimeOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => TimeOnly.Parse(reader.GetString() ?? "00:00");

    public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString("HH:mm"));
}
