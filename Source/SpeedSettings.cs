using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using GamesByMalcs.Melvor2.Saves;
using MelvorModLoader;

namespace MelvorSpeed;

internal enum Rate { Online, Offline, Combat, OfflineCombat }

// A missing override follows its parent. This keeps v1.1 settings working
// without rewriting them or enabling combat for an existing character.
internal sealed record SpeedSettings(
    int Speed = 1, bool Offline = true, bool Combat = false, bool Uncapped = false,
    int? OfflineSpeed = null, int? CombatSpeed = null, int? OfflineCombatSpeed = null)
{
    public bool Valid() => Speed is >= 1 and <= SpeedSession.Max
        && OfflineSpeed is null or (>= 1 and <= SpeedSession.Max)
        && CombatSpeed is null or (>= 1 and <= SpeedSession.Max)
        && OfflineCombatSpeed is null or (>= 1 and <= SpeedSession.Max);

    public Rate? Follows(Rate rate) => rate switch
    {
        Rate.Offline when OfflineSpeed == null => Rate.Online,
        Rate.Combat when CombatSpeed == null => Rate.Online,
        Rate.OfflineCombat when OfflineCombatSpeed == null =>
            CombatSpeed.HasValue ? Rate.Combat : Rate.Offline,
        _ => null
    };

    // Show the configured value even when an on/off switch temporarily blocks it.
    public int Value(Rate rate) => rate switch
    {
        Rate.Online => Speed,
        Rate.Offline => OfflineSpeed ?? Speed,
        Rate.Combat => CombatSpeed ?? Speed,
        Rate.OfflineCombat => OfflineCombatSpeed ?? CombatSpeed ?? OfflineSpeed ?? Speed,
        _ => throw new ArgumentOutOfRangeException(nameof(rate))
    };

    public bool Enabled(Rate rate) => rate switch
    {
        Rate.Offline => Offline,
        Rate.Combat => Combat,
        Rate.OfflineCombat => Offline && Combat,
        _ => true
    };

    public int Effective(Rate rate) => Enabled(rate) ? Value(rate) : 1;

    public SpeedSettings WithRate(Rate rate, int? value)
    {
        if (value is int n) value = Math.Clamp(n, 1, SpeedSession.Max);
        return rate switch
        {
            Rate.Online => this with { Speed = value ?? 1 },
            Rate.Offline => this with { OfflineSpeed = value },
            Rate.Combat => this with { CombatSpeed = value },
            Rate.OfflineCombat => this with { OfflineCombatSpeed = value },
            _ => throw new ArgumentOutOfRangeException(nameof(rate))
        };
    }

    public SpeedSettings ResetRates() => this with
    {
        Speed = 1, OfflineSpeed = null, CombatSpeed = null, OfflineCombatSpeed = null
    };
}

// Only mod preferences are written, one file for each local character ID.
internal sealed class SettingsStore(ModContext ctx)
{
    private static readonly PropertyInfo? ActiveId = typeof(SaveManager)
        .GetProperty("ActiveSaveId", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
    private readonly string _folder = Path.Combine(ctx.Directory, "settings");

    public Guid ReadId()
    {
        try { return ActiveId?.GetValue(null) is Guid id ? id : Guid.Empty; }
        catch (Exception e) { ctx.Log("Cannot read character ID: " + e.Message); return Guid.Empty; }
    }

    private string FileFor(Guid id) => Path.Combine(_folder, $"{id:N}.json");

    public SpeedSettings Read(Guid id)
    {
        if (id == Guid.Empty) return new();
        try
        {
            string file = FileFor(id);
            if (File.Exists(file))
            {
                var settings = JsonSerializer.Deserialize<SpeedSettings>(File.ReadAllText(file));
                if (settings != null && settings.Valid()) return settings;
            }
        }
        catch (Exception e) { ctx.Log("Invalid mod settings, using defaults: " + e.Message); }
        return new();
    }

    public bool Write(Guid id, SpeedSettings settings)
    {
        if (id == Guid.Empty || id != ReadId()) return false;
        try
        {
            Directory.CreateDirectory(_folder);
            string file = FileFor(id);
            string temp = file + "." + Environment.ProcessId + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings));
            File.Move(temp, file, true);
            return true;
        }
        catch (Exception e) { ctx.Log("Could not store mod settings: " + e.Message); return false; }
    }
}
