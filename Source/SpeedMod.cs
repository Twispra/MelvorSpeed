using System;
using System.Runtime.CompilerServices;
using GamesByMalcs.Melvor2;
using Godot;
using MelvorModLoader;

namespace MelvorSpeed;

public sealed class SpeedMod : IMod
{
    private SpeedSession _session = null!;
    private OfflineSpeed _offline = null!;
    private ModContext _ctx = null!;
    private ModWindow _toggle = null!, _reset = null!;
    private GameDriver? _driver;
    private Func<Game?> _current = null!;
    private SpeedPanel? _panel;
    private bool _stopped;
    private bool _limited, _fighting;
    private ulong _limitedUntil;

    // Read the actual driver binding. During offline catch-up it can be null even
    // when the character view and a fully loaded Game are still present.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_Game")]
    private static extern Game? BoundGame(GameDriver driver);

    public void OnLoad(ModContext ctx)
    {
        _ctx = ctx;
        var store = new SettingsStore(ctx);
        _session = new SpeedSession(store);
        _offline = new OfflineSpeed(ctx, store, _session);
        _current = Current;
        _toggle = ctx.AddWindow("游戏倍速", Toggle, Key.F10);
        _reset = ctx.AddWindow("恢复 1×", () => Select(_session.Settings.ResetRates()), Key.F9);
        _toggle.Changed += Refresh;
        _reset.Changed += Refresh;
        ctx.Tree.PhysicsFrame += Step;
        _offline.Start();
        ctx.Log("Ready. 1x for new characters. Combat speed-up is opt-in.");
    }

    private Game? Current()
    {
        // Check Paused before touching anything owned by the offline worker.
        if (_ctx.Tree.Paused || _driver is not { } d || !GodotObject.IsInstanceValid(d)
            || !d.IsInsideTree() || !d.IsPhysicsProcessing() || !d.CanProcess()
            || d.IsQueuedForDeletion()) return null;
        var game = BoundGame(d);
        return game is { IsSaveLoaded: true, Flags.IsOffline: false } ? game : null;
    }

    private void Step()
    {
        if (_stopped) return;
        try
        {
            if (!_ctx.Tree.Paused && (_driver == null || !GodotObject.IsInstanceValid(_driver)
                || !_driver.IsInsideTree()))
                _driver = GameAccess.FindNode<GameDriver>();

            bool changed = _session.Bind(Current());
            bool fighting = _session.Fighting;
            if (changed)
            {
                if (_session.Settings.Speed > 1 || _session.Settings.Effective(Rate.Combat) > 1)
                    EnsurePanel();
                _panel?.CharacterChanged();
            }
            if (changed || fighting != _fighting)
            {
                _fighting = fighting;
                _limited = false;
                _limitedUntil = 0;
                Refresh();
            }
            if (!_session.Active) return;
            bool overBudget = _session.Advance(_current, fighting);
            if (!overBudget && !_limited) return;
            ulong now = Time.GetTicksMsec();
            if (overBudget) _limitedUntil = now + 1200;
            bool limited = now < _limitedUntil;
            if (_limited != limited)
            {
                _limited = limited;
                Refresh();
            }
        }
        catch (Exception e) { Stop(e); }
    }

    private SpeedPanel EnsurePanel() => _panel ??= new SpeedPanel(_ctx.Tree, Select);

    private void Toggle()
    {
        if (_stopped || !_session.Active || _ctx.Tree.Paused) return;
        try
        {
            EnsurePanel().Toggle();
            Refresh();
        }
        catch (Exception e) { Stop(e); }
    }

    private void Select(SpeedSettings settings)
    {
        if (_stopped || !_session.Active || _ctx.Tree.Paused) return;
        try
        {
            _session.Select(settings);
            _fighting = _session.Fighting;
            _limited = false;
            _limitedUntil = 0;
            Refresh();
        }
        catch (Exception e) { Stop(e); }
    }

    private void Refresh() => _panel?.Update(_session.Settings, _limited, _fighting, _session.Saved,
        _toggle.KeyLabel, _reset.KeyLabel);

    private void Stop(Exception e)
    {
        _stopped = true;
        _session.Bind(null);
        _ctx.Tree.PhysicsFrame -= Step;
        _offline.Stop();
        _ctx.Log("Speed disabled and restored to 1x. " + e);
        _panel?.Remove();
    }
}
