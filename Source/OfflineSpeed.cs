using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Core.SleepDetection;
using GamesByMalcs.Melvor2.OfflineProgress;
using Godot;
using MelvorModLoader;

namespace MelvorSpeed;

// 0.11.9 binds and shows OfflineView synchronously, then pauses the tree and
// starts its own worker. Only adjust the native duration in that first signal.
internal sealed class OfflineSpeed(ModContext ctx, SettingsStore store, SpeedSession session)
{
    private const BindingFlags Members = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    private static readonly double MaxTime = Math.Floor(TimeSpan.MaxValue.TotalMilliseconds) - 1;
    private OfflineView? _view;
    private SleepDetector? _sleep;
    private ProgressCounter? _counter;
    private double _original, _wakeMs;
    private ulong _wakeFrame;
    private CanvasLayer? _layer;
    private Button? _stop;

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_Counter")]
    private static extern ProgressCounter? CounterOf(OfflineView view);

    public void Start()
    {
        ctx.Tree.NodeAdded += Observe;
        if (GameAccess.FindNode<OfflineView>() is { } view) Observe(view);
        if (GameAccess.FindNode<SleepDetector>() is { } detector) Observe(detector);
    }

    public void Stop()
    {
        ctx.Tree.NodeAdded -= Observe;
        if (GodotObject.IsInstanceValid(_view)) _view!.VisibilityChanged -= VisibilityChanged;
        if (GodotObject.IsInstanceValid(_sleep)) _sleep!.Wake -= RememberWake;
        _layer?.QueueFree();
    }

    private void Observe(Node node)
    {
        if (node is OfflineView view && view != _view)
        {
            if (GodotObject.IsInstanceValid(_view)) _view!.VisibilityChanged -= VisibilityChanged;
            _view = view;
            view.VisibilityChanged += VisibilityChanged;
        }
        if (node is SleepDetector detector && detector != _sleep)
        {
            if (GodotObject.IsInstanceValid(_sleep)) _sleep!.Wake -= RememberWake;
            _sleep = detector;
            detector.Wake += RememberWake;
        }
    }

    private void RememberWake(object? sender, SleepWakeEventArgs e)
    {
        _wakeMs = e.SleepTime * 1000;
        _wakeFrame = Engine.GetProcessFrames();
    }

    private void VisibilityChanged()
    {
        try
        {
            if (_view == null || !_view.Visible)
            {
                _counter = null;
                if (_layer != null) _layer.Visible = false;
                return;
            }
            if (ctx.Tree.Paused || CounterOf(_view) is not { } counter || counter == _counter) return;
            var (current, original) = counter.GetProgress();
            if (current != 0 || original <= 0 || !double.IsFinite(original)) return;
            var game = GameAccess.CurrentGame ?? session.Character;
            if (game is not { IsSaveLoaded: true }) return;
            _counter = counter;
            _original = original;
            var settings = ReferenceEquals(game, session.Character) ? session.Settings : store.Read(store.ReadId());
            int factor = settings.Offline && (settings.Combat || !SpeedSession.InCombat(game)) ? settings.Speed : 1;
            double raw = settings.Uncapped ? UncappedDuration(game, counter, original) : original;
            double target = raw * factor;
            if (!double.IsFinite(target) || target > MaxTime || target < original)
            {
                ctx.Log("Invalid offline duration. Using the original calculation.");
                return;
            }

            if (settings.Uncapped) counter.SetMaxCap(MaxTime);
            if (target == original) return;
            counter.SetMax(target); // applies the current character's cap unless explicitly disabled
            double actual = counter.GetProgress().Max;
            ctx.Log($"Offline hours: {raw / 3600000:0.####} x {factor} -> {actual / 3600000:0.####}");
            if (actual > original) ShowStop(actual);
        }
        catch (Exception e) { ctx.Log("Offline adjustment unavailable: " + e.Message); }
    }

    private double UncappedDuration(Game game, ProgressCounter counter, double original)
    {
        if (original < (game.OfflineProgress?.Component?.MaxOfflineTime ?? TimeSpan.FromDays(1).TotalMilliseconds))
            return original;

        // During first entry Main.State still refers to the previous screen.
        // The subscribed game state holds the precise gap *before* SetMax clipped it.
        if (typeof(Game).GetField("OfflineRequested", Members)?.GetValue(game) is Delegate handlers)
        {
            foreach (var handler in handlers.GetInvocationList())
            {
                if (handler.Target is not IGameState state || !ReferenceEquals(state.Game, game)) continue;
                object? Read(string name) => state.GetType().GetProperty(name, Members)?.GetValue(state);
                if (ReferenceEquals(Read("OfflineCounter"), counter) && Read("IsRunningLoadOffline") is true
                    && Read("LoadOfflineDiff") is double ms && ms >= original)
                    return ms;
            }
        }
        if (_wakeMs >= original && _wakeFrame == Engine.GetProcessFrames()) return _wakeMs;
        // A timestamp belongs only to a fresh load. Reusing it after sleep would
        // award the same time twice. Do not estimate short, already accurate gaps.
        if (!ReferenceEquals(session.Character, game) && game.LoadedSaveTimestamp != default)
            return Math.Max(original, (DateTime.Now - game.LoadedSaveTimestamp).TotalMilliseconds);
        return original;
    }

    private void ShowStop(double duration)
    {
        if (_layer == null)
        {
            _layer = new CanvasLayer { Layer = 118, Name = "MelvorSpeedOffline", ProcessMode = Node.ProcessModeEnum.Always };
            var bottom = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            bottom.AddThemeConstantOverride("margin_bottom", 30);
            _layer.AddChild(bottom);
            bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _stop = SpeedPanel.MakeButton("", StopExtra, 40, 16);
            _stop.Name = "StopExtraOffline";
            _stop.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            _stop.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
            _stop.AddThemeFontOverride("font", new SystemFont { FontNames = ["Microsoft YaHei UI", "Microsoft YaHei"] });
            _stop.TooltipText = "保留原版应得的进度及已完成的额外进度。";
            bottom.AddChild(_stop);
            ctx.Tree.Root.AddChild(_layer);
        }
        string time = duration >= 3600000 ? $"{duration / 3600000:0.##} 小时" : $"{duration / 1000:0.#} 秒";
        _stop!.Text = $"结算目标 {time}    ·    停止追加";
        _layer.Visible = true;
    }

    private void StopExtra()
    {
        // While paused, only call the counter's synchronized methods. The
        // original worker owns all game entities and the offline summary.
        if (_counter is not { } counter || _layer == null || !_layer.Visible) return;
        var (current, max) = counter.GetProgress();
        if (current < max) counter.SetMax(Math.Max(current, _original));
        var after = counter.GetProgress();
        if (after.Current > after.Max) counter.SetMax(after.Current);
        _layer.Visible = false;
    }
}
