using Godot;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Components.Actions;
using GamesByMalcs.Melvor2.Entities;
using GamesByMalcs.Melvor2.Entities.Combat;
using GamesByMalcs.Melvor2.Core.TickTimer;
using GamesByMalcs.Melvor2.Core.SleepDetection;
using GamesByMalcs.Melvor2.GameMenus;
using GamesByMalcs.Melvor2.OfflineProgress;
using GamesByMalcs.Melvor2.Saves;
using MelvorModLoader;
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Timer = Godot.Timer;

public class TicksProxy : DispatchProxy
{
    public int Count, Fires, DelayMs;
    public Action? NextTick;
    public TickTimer Clock = new(true, true);
    public TicksProxy() { Clock.Fired += (_, __) => ++Fires; }
    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (method?.Name != "Tick") throw new InvalidOperationException(method?.Name);
        Count++;
        var callback = NextTick;
        NextTick = null;
        callback?.Invoke();
        if (DelayMs > 0) System.Threading.Thread.Sleep(DelayMs);
        Clock.Tick();
        return null;
    }
}

// No game scene, character file or platform services are involved.
public partial class MemoryGameView : GameView
{
    public override void _Ready() { }

    public void ShowGame(Game? game) =>
        typeof(GameView).GetProperty("Game", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, game);
}

public partial class Test : Node
{
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
    static object? Static(Type type, string method, params object[] args) => type.GetMethod(method, Hidden)!.Invoke(null, args);
    static void Set(object obj, string field, object? val) => obj.GetType().GetField(field, Hidden)!.SetValue(obj, val);
    GameDriver Driver = null!;
    OfflineView Offline = null!;
    Game? Current;
    TicksProxy Ticks = null!;
    SceneTree Tree = null!;
    string BaseDir = "";
    readonly Guid FirstSlot = Guid.NewGuid(), SecondSlot = Guid.NewGuid(), LegacySlot = Guid.NewGuid();
    string? SettingsDir;
    static void Require(bool ok, string note) { if (!ok) throw new Exception("Check failed: " + note); GD.Print("PASS " + note); }
    static IEnumerable<Node> Nodes(Node n)
    {
        yield return n;
        foreach (var c in n.GetChildren()) foreach (var q in Nodes(c)) yield return q;
    }
    static void SetSlot(Guid id) => typeof(SaveManager).GetProperty("ActiveSaveId", Hidden)!.SetValue(null, id);
    void OpenCharacter(Guid id = default)
    {
        // Only the fields that drive ticking are used. No save slot is opened.
        SetSlot(id);
        Current = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
        var flags = Activator.CreateInstance(typeof(Game).GetNestedType("GameFlags", Hidden)!, true);
        var ent = DispatchProxy.Create<ITickingEntity, TicksProxy>();
        Ticks = (TicksProxy)ent;
        Set(Current, "_flags", flags);
        Set(Current, "<ActionManager>k__BackingField", new ActiveActionManager(null!));
        Set(Current, "<LoadedSaveTimestamp>k__BackingField", DateTime.Now);
        Set(Current, "<TickingEntities>k__BackingField", new List<ITickingEntity> { ent });
        Set(Current, "<IsSaveLoaded>k__BackingField", true);
        Set(Driver, "<Game>k__BackingField", Current);
    }
    void SetCombat(bool active)
    {
        var actions = (List<ActionComponent>)Current!.ActionManager.ActiveActions;
        actions.Clear();
        if (!active) return;
        var combat = (CombatActionComponent)RuntimeHelpers.GetUninitializedObject(typeof(CombatActionComponent));
        typeof(ActionComponent).GetProperty(nameof(ActionComponent.IsStarted))!.SetValue(combat, true);
        actions.Add(combat);
    }

    // Create the game's actual offline worker without calling the normal
    // constructor, which expects a whole application and a loaded save.
    object Worker(ProgressCounter counter)
    {
        var type = typeof(GamesByMalcs.Melvor2.Main).GetNestedType("GameState", Hidden)!;
        var state = RuntimeHelpers.GetUninitializedObject(type);
        GC.SuppressFinalize(state);
        Set(state, "<Game>k__BackingField", Current);
        Set(state, "<OfflineCounter>k__BackingField", counter);
        return state;
    }

    // Use the actual Godot visibility signal and game counter.
    const double Hour = 3_600_000;
    ProgressCounter BeginOffline(double hours, MemoryGameView? view = null, bool load = false)
    {
        var counter = new ProgressCounter();
        counter.SetMaxCap(24 * Hour);
        counter.SetMax(hours * Hour);
        if (load)
        {
            var state = Worker(counter);
            Set(state, "<IsRunningLoadOffline>k__BackingField", true);
            Set(state, "<LoadOfflineDiff>k__BackingField", hours * Hour);
            Current!.OfflineRequested += state.GetType().GetMethod("GameOfflineRequestedHandler", Hidden)!
                .CreateDelegate<EventHandler<SleepWakeEventArgs>>(state);
        }
        view?.ShowGame(Current);
        try
        {
            Current!.OnOfflineProgressStart();
            Driver.Unbind();
            Set(Offline, "<Counter>k__BackingField", counter);
            Offline.Visible = true;
            Tree.Paused = true;
            return counter;
        }
        finally { view?.ShowGame(null); }
    }

    async Task EndOffline()
    {
        await Frames(1);
        Tree.Paused = false;
        Offline.Unbind();
        Set(Driver, "<Game>k__BackingField", Current);
        Offline.Visible = false;
        var flags = Current!.Flags;
        flags.GetType().GetProperty("IsOffline")!.SetValue(flags, false);
        await Frames(4);
    }
    async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
    }
    public override void _Ready() { Callable.From(Run).CallDeferred(); }
    async void Run()
    {
        Tree = GetTree(); Tree.Root.ContentScaleMode = Window.ContentScaleModeEnum.Viewport; Tree.Root.ContentScaleSize = new Vector2I(1100, 680);
        int exit = 1;
        try
        {
            BaseDir = ProjectSettings.GlobalizePath("res://");
            Static(typeof(Loader).Assembly.GetType("MelvorModLoader.Log")!, "StartNewSession", Path.Combine(BaseDir, ".godot"));

            Static(typeof(GameAccess), "Watch");
            Offline = new OfflineView { Visible = false, ProcessMode = ProcessModeEnum.Disabled };
            AddChild(Offline);
            Driver = new GameDriver();
            foreach (var timer in Driver.GetChildren(true).OfType<Timer>()) { timer.Autostart = false; timer.Stop(); timer.ProcessMode = ProcessModeEnum.Disabled; }
            AddChild(Driver);
            Require(Driver.GetChildren(true).OfType<Timer>().Count(t => !t.IsStopped()) == 0, "automatic save timers disabled");
            Require(GameAccess.FindNode<GameDriver>() == Driver, "loader finds GameDriver");
            GD.Print("Driver physics enabled=", Driver.IsPhysicsProcessing());
            OpenCharacter();
            await Frames(2);
            var count = Ticks.Count;
            await Frames(60);
            GD.Print("Original driver ticks: ", Ticks.Count - count);
            Require(Ticks.Count - count == 60, "60 physics frames = 60 original ticks");
            await CheckMod();
            GD.Print("HARNESS PASS");
            exit = 0;
        }
        catch (Exception e) { GD.PrintErr("HARNESS FAILURE ", e); }
        finally
        {
            SetSlot(Guid.Empty);
            if (Driver != null) Set(Driver, "<Game>k__BackingField", null);
            // Only the synthetic profiles in this test project's mod sandbox.
            if (SettingsDir != null)
                foreach (var id in new[] { FirstSlot, SecondSlot, LegacySlot })
                    File.Delete(Path.Combine(SettingsDir, $"{id:N}.json"));
            Tree.Paused = false;
            Tree.Quit(exit);
        }
    }
    Button Named(string name) => Nodes(Tree.Root).OfType<Button>().Single(b => b.Name == name);

    void Click(Control control)
    {
        var center = control.GetGlobalRect().GetCenter();
        using var move = new InputEventMouseMotion { Position = center, GlobalPosition = center };
        Tree.Root.PushInput(move, true);
        foreach (bool down in new[] { true, false })
        {
            using var mouse = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = center, GlobalPosition = center, Pressed = down };
            Tree.Root.PushInput(mouse, true);
        }
    }

    void TapHotkey(Key key)
    {
        foreach (bool down in new[] { true, false })
        {
            using var ev = new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down };
            Input.ParseInputEvent(ev);
            Input.FlushBufferedEvents();
            Static(typeof(Hotkeys), "OnFrame", Tree);
        }
    }

    async Task CheckOffline(double expectedHours, string description, double elapsedHours = 1)
    {
        var counter = BeginOffline(elapsedHours);
        Require(counter.GetProgress() == (0, expectedHours * Hour), description);
        await EndOffline();
    }

    async Task CheckMod()
    {
        var path = System.Environment.GetEnvironmentVariable("TEST_MOD_PATH") ?? Path.GetFullPath(Path.Combine(BaseDir, "..", "MelvorSpeed.dll"));
        if (!File.Exists(path)) throw new FileNotFoundException("Expected a staged mod for this test", path);
        var bootstrap = typeof(Loader).Assembly.GetType("MelvorModLoader.Bootstrap")!;
        var sandbox = Path.Combine(BaseDir, ".godot", "test", "mods");
        var dir = Path.Combine(sandbox, "MelvorSpeed");
        SettingsDir = Path.Combine(dir, "settings");
        Directory.CreateDirectory(dir);
        File.Copy(path, Path.Combine(dir, "MelvorSpeed.dll"), true);
        bootstrap.GetField("ModsDir", Hidden)!.SetValue(null, sandbox);
        bootstrap.GetField("Alc", Hidden)!.SetValue(null, AssemblyLoadContext.GetLoadContext(typeof(Loader).Assembly));
        Static(typeof(Loader), "Start");
        await Frames(4);
        Require(Loader.LoadedMods.SequenceEqual(new[] { "MelvorSpeed" }) && !Loader.FailedMods.Any(), "loader discovers exactly one MelvorSpeed mod");
        var win = Hotkeys.Windows.First(w => w.Mod == "MelvorSpeed");
        GD.Print("Press: ", win.Title);
        win.Press();
        await Frames(5);
        GD.Print("Buttons: ", string.Join(",", Nodes(Tree.Root).OfType<Button>().Select(b => b.Text)));
        var five = Nodes(Tree.Root).OfType<Button>().Single(b => b.Text == "5×");
        Require(five.IsVisibleInTree() && !five.Disabled, "5× choice displayed and enabled");
        var layer = Nodes(Tree.Root).OfType<CanvasLayer>().Single(l => l.Name == "MelvorSpeed");
        var panel = Nodes(layer).OfType<PanelContainer>().First(p => p.IsVisibleInTree());
        var close = Nodes(panel).OfType<Button>().Single(b => b.Text.StartsWith("关闭"));
        bool NoOverlay() => !Nodes(layer).OfType<Control>().Any(c => c.IsVisibleInTree());
        bool HasStatus(params string[] parts) => Nodes(panel).OfType<Label>()
            .Any(label => label.IsVisibleInTree() && parts.All(s => label.Text.Contains(s)));
        var panelRect = panel.GetGlobalRect();
        GD.Print("Dialog extent=", panelRect, ", viewport=", Tree.Root.GetVisibleRect());
        var controls = Nodes(panel).OfType<Control>().Where(c => c.IsVisibleInTree() && c is Button or Label or HSlider).ToArray();

        Require(Tree.Root.GetVisibleRect().Encloses(panelRect) && controls.All(c => panelRect.Encloses(c.GetGlobalRect())), "all controls inside dialog and viewport");
        Require(!controls.Any(c => controls.Any(d => c != d && c.GetGlobalRect().Intersects(d.GetGlobalRect()))), "control rectangles do not overlap");
        void Press(string text) => Nodes(Tree.Root).OfType<Button>().Single(b => b.Text == text).EmitSignal(BaseButton.SignalName.Pressed);
        Click(five);
        await Frames(3);
        int a = Ticks.Count, f = Ticks.Fires;
        await Frames(60);
        GD.Print("5x ticks=", Ticks.Count - a, " game timer firings=", Ticks.Fires - f);
        Require(Ticks.Count - a == 300 && Ticks.Fires - f == 5, "5× speed on 60 physics frames");
        Require(HasStatus("当前在线", "5×"), "open panel displays the live online rate");
        Tree.Paused = true;
        a = Ticks.Count;
        await Frames(12);
        Require(Ticks.Count == a, "no ticks while paused");
        Tree.Paused = false;
        await Frames(60);
        GD.Print("Unpaused ticks=", Ticks.Count - a);
        Require(Ticks.Count - a == 60, "resumes at 1× without catch-up");
        if (!five.IsVisibleInTree()) win.Press();
        await Frames(4);
        Press("100×");
        await Frames(3);
        a = Ticks.Count;
        await Frames(60);
        GD.Print("100x ticks=", Ticks.Count - a);
        Require(Ticks.Count - a > 300 && Ticks.Count - a <= 6000, "100× accelerates inside time budget");

        TapHotkey(Key.F9);
        a = Ticks.Count;
        await Frames(15);
        Require(Ticks.Count - a == 15, "F9 returns to 1×");
        bool wasOpen = five.IsVisibleInTree();
        TapHotkey(Key.F10);
        await Frames(2);
        Require(five.IsVisibleInTree() != wasOpen, "F10 keyboard toggle works");
        if (!five.IsVisibleInTree()) TapHotkey(Key.F10);
        await Frames(4);
        var slider = Nodes(Tree.Root).OfType<HSlider>().Single();
        slider.Value = 8;
        Press("−");
        a = Ticks.Count;
        await Frames(10);
        Require(Ticks.Count - a == 70 && slider.Value == 7, "slider and decrement work");
        Press("+");
        a = Ticks.Count;
        await Frames(10);
        Require(Ticks.Count - a == 80 && slider.Value == 8, "increment works");
        Press("5×");
        a = Ticks.Count;
        await Frames(10);
        Require(Ticks.Count - a == 50, "5× set before direct character change");
        foreach (int n in new[] { 1, 2, 3, 5, 10, 20, 50, 100 })
        {
            var bt = Nodes(Tree.Root).OfType<Button>().Single(b => b.Text == $"{n}×");
            Click(bt);
            await Frames(4);
            int start = Ticks.Count;
            await Frames(20);
            Require(Ticks.Count - start == 20 * n && bt.ButtonPressed, $"preset {n}×");
        }
        Ticks.DelayMs = 6;
        int baseline = Ticks.Count;
        await Frames(5);
        Ticks.DelayMs = 0;
        Require(Ticks.Count - baseline == 10, "5ms overload protection limits extra work");
        Require(HasStatus("100×", "已限速"), "overload warning appears in the open panel");
        TapHotkey(Key.F10);
        await Frames(3);
        Require(NoOverlay(), "F10 hides all controls even when speed is limited");
        TapHotkey(Key.F9);
        a = Ticks.Count;
        await Frames(2);
        Require(Ticks.Count - a == 2 && NoOverlay(), "F9 resets speed without showing an overlay");
        win.Press();
        await Frames(3);
        Require(HasStatus("当前在线", "1×"), "reopening after F9 shows the reset rate");
        Press("5×");
        await Frames(3);
        var old = Ticks;
        a = old.Count;
        OpenCharacter();
        await Frames(60);
        GD.Print("Second character ticks=", Ticks.Count);
        Require(old.Count == a && Ticks.Count == 60, "second character defaults to 1×");
        if (!five.IsVisibleInTree()) win.Press();
        await Frames(4);
        Press("5×");
        a = Ticks.Count;
        Driver.Unbind();
        await Frames(5);
        Require(Ticks.Count == a, "unbound driver stops tick advancement");
        Set(Driver, "<Game>k__BackingField", Current);
        await Frames(5);
        Require(Ticks.Count - a == 5, "driver rebound defaults to 1×");
        if (!five.IsVisibleInTree()) win.Press();
        await Frames(4);
        Press("5×");
        a = Ticks.Count;
        Current!.OnOfflineProgressStart();
        await Frames(5);
        Require(Ticks.Count - a == 5, "offline flag prevents extra ticks even if driver bound");

        async Task OpenPanel()
        {
            if (!five.IsVisibleInTree()) win.Press();
            await Frames(3);
        }
        OpenCharacter(FirstSlot);
        await Frames(4);
        await OpenPanel();
        Require(Named("OfflineToggle").ButtonPressed && !Named("CombatToggle").ButtonPressed
            && !Named("UncapToggle").ButtonPressed, "new profiles enable capped offline speed but not combat");
        Press("5×");
        await Frames(3);
        Click(close);
        await Frames(3);
        Require(NoOverlay(), "close button leaves the game unobstructed at 5×");
        SetCombat(true);
        a = Ticks.Count;
        await Frames(12);
        Require(Ticks.Count - a == 12, "combat defaults to original speed");
        Require(NoOverlay(), "entering combat leaves the panel hidden");
        await OpenPanel();
        Require(HasStatus("当前战斗", "1×"), "panel shows actual combat speed while combat acceleration is off");
        await CheckOffline(1, "combat defaults to original offline duration");
        await OpenPanel();
        Click(Named("CombatToggle"));
        a = Ticks.Count;
        await Frames(12);
        Require(Ticks.Count - a == 60, "combat toggle enables accelerated ticks");
        Require(HasStatus("当前战斗", "5×"), "panel displays enabled combat speed");
        await CheckOffline(5, "combat toggle also applies to offline duration");
        SetCombat(false);
        await Frames(3);
        Require(NoOverlay(), "leaving combat does not display a persistent speed badge");
        await OpenPanel();
        Require(HasStatus("当前在线", "5×"), "panel shows the online rate after combat");
        Click(Named("OfflineToggle"));
        await CheckOffline(1, "offline disabled leaves the counter untouched");

        OpenCharacter(SecondSlot);
        await Frames(4);
        await OpenPanel();
        Require(slider.Value == 1, "a different profile starts at 1×");
        Press("100×");
        await CheckOffline(24, "100× one hour respects the 24-hour cap by default");
        await OpenPanel();
        Click(Named("UncapToggle"));
        await CheckOffline(100, "100× one hour without the normal cap yields 100 hours");
        var shortGap = BeginOffline(12.0 / 3600);
        var worker = Worker(shortGap);
        int before = Ticks.Count;
        worker.GetType().GetMethod("RunOfflineTicks", Hidden)!.Invoke(worker, null);
        Require(Math.Abs(Ticks.Count - before - 72000) <= 1 && shortGap.GetTimeLeft() < 17,
            "native worker simulated 12 seconds at 100× (1200 seconds at 60 ticks/s)");
        await EndOffline();
        await OpenPanel();
        Click(Named("OfflineToggle"));
        await CheckOffline(1, "uncapping alone does not multiply time");
        await OpenPanel();
        Click(Named("OfflineToggle"));
        foreach (double elapsed in new[] { 0.25, 2.0 })
        {
            var counter = BeginOffline(1);
            counter.SetProgress(elapsed * Hour);
            await Frames(3);
            var stop = Named("StopExtraOffline");
            Require(stop.IsVisibleInTree(), "stop extra simulation button is visible");
            Click(stop);
            await Frames(2);
            Require(counter.GetProgress() == (elapsed * Hour, Math.Max(1, elapsed) * Hour),
                "stopping extra simulation preserves normal and completed progress");
            await EndOffline();
        }

        OpenCharacter(FirstSlot);
        SetCombat(true);
        await Frames(4);
        await OpenPanel();
        a = Ticks.Count;
        await Frames(10);
        Require(slider.Value == 5 && Ticks.Count - a == 50, "reopening the first profile restores speed and combat");
        await CheckOffline(1, "reopening first profile restores offline disabled");
        TapHotkey(Key.F9);
        await Frames(4);

        // A game view may be bound before the first physics frame. Attach an
        // empty view, provide Game only during the signal and avoid save hooks.
        var memoryView = new MemoryGameView { ProcessMode = ProcessModeEnum.Disabled };
        AddChild(memoryView);
        OpenCharacter(SecondSlot);
        Set(Current!, "<LoadedSaveTimestamp>k__BackingField", DateTime.Now.AddHours(-31));
        var actual = BeginOffline(30, memoryView, load: true);
        Require(actual.GetProgress().Max == 3_000 * Hour,
            "first load uses the game's exact unclipped gap, not the wall clock");
        await EndOffline();
        memoryView.QueueFree();
        await CheckOffline(2_400, "later sessions ignore the stale load timestamp", elapsedHours: 24);
        OpenCharacter(FirstSlot);
        await Frames(5);
        Require(Ticks.Count == 5, "F9 persists the 1× selection in the first profile");
        await CheckIndependentRates(slider, OpenPanel);
    }

    async Task CheckIndependentRates(HSlider slider, Func<Task> openPanel)
    {
        // Click only after layout has settled. Offline transitions rebind the
        // driver, so open the panel again before the next set of edits.
        async Task Choose(string nameOrText)
        {
            var button = Nodes(Tree.Root).OfType<Button>()
                .Single(b => b.Name == nameOrText || b.Text == nameOrText);
            if (!button.IsVisibleInTree() || button.Disabled)
                throw new Exception($"Cannot click {nameOrText}");
            Click(button);
            await Frames(3);
        }
        async Task Page(string name, int rate)
        {
            await Choose(name);
            Require(slider.Value == rate, $"{name} displays {rate}×");
        }
        async Task Online(bool combat, int rate)
        {
            SetCombat(combat);
            await Frames(3);
            int start = Ticks.Count;
            await Frames(10);
            Require(Ticks.Count - start == 10 * rate, $"online combat={combat} runs at {rate}×");
        }

        // A real 1.1 settings shape has no individual multiplier fields.
        Directory.CreateDirectory(SettingsDir!);
        var profile = Path.Combine(SettingsDir!, $"{LegacySlot:N}.json");
        File.WriteAllText(profile, """{"Speed":3,"Offline":true,"Combat":true,"Uncapped":true}""");
        OpenCharacter(LegacySlot);
        await Frames(4);
        await openPanel();
        Require(slider.Value == 3 && Named("OfflineToggle").ButtonPressed &&
            Named("CombatToggle").ButtonPressed && Named("UncapToggle").ButtonPressed,
            "1.1 profiles preserve their speed and switches");
        await Online(false, 3);
        await Online(true, 3);
        await CheckOffline(3, "legacy combat follows the original rate offline");
        SetCombat(false);
        await CheckOffline(3, "legacy non-combat follows the original rate offline");

        await openPanel();
        await Page("OfflineTab", 3);
        Click(slider);
        await Frames(3);
        Require(slider.Value > 3, "mouse can change the offline slider");
        await Choose("5×");
        await Online(true, 3);
        await CheckOffline(5, "without a combat override, offline combat follows offline");
        await openPanel();
        await Page("CombatTab", 3);
        await Choose("10×");
        await Choose("−");
        await Online(false, 3);
        await Online(true, 9);
        await CheckOffline(9, "an independent combat rate takes priority over the offline rate");

        await openPanel();
        await Page("OfflineCombatTab", 9);
        await Choose("20×");
        await Choose("+");
        await Page("OnlineTab", 3);
        await Choose("1×");
        await Online(false, 1);
        await Online(true, 9);
        await CheckOffline(21, "an independent offline combat rate overrides both parent rates");
        SetCombat(false);
        await CheckOffline(5, "offline non-combat retains its independent rate");

        // Recreate the character and make all four rate checks on restored state.
        OpenCharacter(FirstSlot);
        await Frames(4);
        OpenCharacter(LegacySlot);
        await Frames(4);
        await openPanel();
        Require(slider.Value == 1, "rebind selects the online page");
        await Page("OfflineTab", 5);
        await Page("CombatTab", 9);
        await Page("OfflineCombatTab", 21);
        await Online(false, 1);
        await Online(true, 9);
        int beforeSwitch = Ticks.Count;
        Ticks.NextTick = () => SetCombat(false);
        await Frames(1);
        Require(Ticks.Count - beforeSwitch == 2,
            "ending combat during an extra tick cancels the remaining extras in that frame");
        SetCombat(true);
        await CheckOffline(21, "offline combat remains independent after reload");
        await openPanel();
        await Choose("CombatToggle");
        await Online(true, 1);
        await CheckOffline(1, "combat switch overrides the offline combat rate");
        await openPanel();
        await Choose("CombatToggle");
        await Choose("OfflineToggle");
        await Online(true, 9);
        await CheckOffline(1, "offline switch overrides the offline combat rate");
        SetCombat(false);
        await CheckOffline(1, "offline switch overrides the independent offline rate");

        await openPanel();
        await Choose("OfflineToggle");
        await Page("OfflineCombatTab", 21);
        await Choose("FollowButton");
        SetCombat(true);
        await CheckOffline(9, "relinking offline combat resumes the independent combat rate");
        await openPanel();
        await Page("CombatTab", 9);
        await Choose("FollowButton");
        await Online(true, 1);
        await CheckOffline(5, "relinking combat restores the offline fallback");
        await openPanel();
        await Page("OfflineTab", 5);
        await Choose("FollowButton");
        await Page("OnlineTab", 1);
        await Choose("2×");
        await Online(true, 2);
        await CheckOffline(2, "all following rates update when online speed changes");

        await openPanel();
        await Page("OfflineTab", 2);
        await Choose("5×");
        await Page("CombatTab", 2);
        await Choose("10×");
        await Page("OfflineCombatTab", 10);
        await Choose("20×");
        TapHotkey(Key.F9);
        await Frames(4);
        using var json = JsonDocument.Parse(File.ReadAllText(profile));
        var settings = json.RootElement;
        Require(settings.GetProperty("Speed").GetInt32() == 1 &&
            new[] { "OfflineSpeed", "CombatSpeed", "OfflineCombatSpeed" }
                .All(key => !settings.TryGetProperty(key, out var value) || value.ValueKind == JsonValueKind.Null),
            "F9 persists 1× and removes all three overrides");
        OpenCharacter(LegacySlot);
        await Frames(4);
        await openPanel();
        Require(Named("OfflineToggle").ButtonPressed && Named("CombatToggle").ButtonPressed &&
            Named("UncapToggle").ButtonPressed, "F9 preserves all switches");
        await Choose("3×");
        await Online(true, 3);
        await CheckOffline(3, "combat follows again after F9 and reload");
        SetCombat(false);
        await CheckOffline(3, "offline follows again after F9 and reload");
    }
}
