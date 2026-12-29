using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using GamesByMalcs.Melvor2.Saves;
using MelvorModLoader;

namespace MelvorSpeed;

internal sealed record SpeedSettings(int Speed = 1, bool Offline = true, bool Combat = false, bool Uncapped = false);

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
                if (settings is { Speed: >= 1 and <= SpeedSession.Max }) return settings;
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
