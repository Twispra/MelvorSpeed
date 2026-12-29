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
    public bool Fighting => Character is { } g && InCombat(g);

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
        if (!Active || !settings.Valid()) return;
        Settings = settings;
        Saved = store.Write(_id, Settings);
    }

    // GameDriver supplies the remaining one tick. No engine or clock settings are changed.
    public bool Advance(Func<Game?> current, bool fighting)
    {
        if (Character is not { } game) return false;
        int target = Settings.Effective(fighting ? Rate.Combat : Rate.Online);
        if (target == 1) return false;
        long start = Stopwatch.GetTimestamp();
        for (int i = 1; i < target; i++)
        {
            // A tick can start or end combat. Never carry the previous rate
            // into a different activity, even for the rest of this frame.
            if (!ReferenceEquals(current(), game) || InCombat(game) != fighting) return false;
            if (i > 1 && Stopwatch.GetTimestamp() - start >= Budget) return true;
            game.PropagateTick();
        }
        return false;
    }
}
