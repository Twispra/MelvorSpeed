using System;
using System.Diagnostics;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Entities.Combat;

namespace MelvorSpeed;

// All work happens on the main thread. Missed extra ticks are never queued.
internal sealed class SpeedSession(SettingsStore store)
{
    public const int Max = 100;
    private static readonly long Budget = Stopwatch.Frequency / 200; // 5 ms per physics step
    private Guid _id;
    public Game? Character { get; private set; }
    public SpeedSettings Settings { get; private set; } = new();
    public bool Saved { get; private set; } = true;
    public bool Active => Character != null;
    public bool CombatBlocked => Character is { } g && !Settings.Combat && InCombat(g);

    public static bool InCombat(Game game)
    {
        var actions = game.ActionManager?.ActiveActions;
        if (actions == null) return false;
        for (int i = 0; i < actions.Count; i++)
            if (actions[i] is CombatActionComponent { IsStarted: true }) return true;
        return false;
    }

    public bool Bind(Game? character)
    {
        if (ReferenceEquals(Character, character)) return false;
        Character = character;
        _id = character == null ? Guid.Empty : store.ReadId();
        Settings = store.Read(_id);
        Saved = character == null || _id != Guid.Empty;
        return true;
    }

    public void Select(SpeedSettings settings)
    {
        if (!Active) return;
        Settings = settings with { Speed = Math.Clamp(settings.Speed, 1, Max) };
        Saved = store.Write(_id, Settings);
    }

    // GameDriver supplies the remaining one tick. No engine or clock settings are changed.
    public int Advance(Func<Game?> current)
    {
        if (Character is not { } game || Settings.Speed == 1) return 0;
        long start = Stopwatch.GetTimestamp();
        int extra = 0;
        while (extra < Settings.Speed - 1 && ReferenceEquals(current(), game) && !CombatBlocked)
        {
            if (extra > 0 && Stopwatch.GetTimestamp() - start >= Budget) break;
            game.PropagateTick();
            extra++;
        }
        return extra;
    }
}
