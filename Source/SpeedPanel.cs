using System;
using System.Collections.Generic;
using Godot;

namespace MelvorSpeed;

internal sealed class SpeedPanel
{
    private static readonly Color Ink = new("121b24"), Gold = new("f5c570"),
        Text = new("f0f3f5"), Muted = new("a7b9c8"), Teal = new("83e1c5");
    private readonly CanvasLayer _layer = new() { Name = "MelvorSpeed", Layer = 115 };
    private readonly ColorRect _shade = new() { Color = new Color(0, 0, 0, .43f), Visible = false };
    private readonly Dictionary<int, Button> _choices = new();
    private readonly Label _value = Caption("", 32, Gold);
    private readonly Label _status = Caption("", 15, Teal);
    private readonly Label _badge = Caption("", 14, Gold);
    private readonly Button _close, _reset, _offline, _combat, _uncap;
    private readonly Label _note = Caption("", 14, Muted);
    private readonly HSlider _slider;
    private readonly Control _badgeHost;
    private SpeedSettings _settings = new();

    public SpeedPanel(SceneTree tree, Action<SpeedSettings> change)
    {
        void Select(int n) => change(_settings with { Speed = n });
        var theme = new Theme
        {
            DefaultFont = new SystemFont { FontNames = ["Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans CJK SC", "Segoe UI"] },
            DefaultFontSize = 16
        };
        _layer.AddChild(_shade);
        _shade.Theme = theme;
        _shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _shade.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) Hide();
        };
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(454, 0), MouseFilter = Control.MouseFilterEnum.Stop
        };
        var frame = Box(Ink, 14, 22, 18, new Color("51606a"));
        frame.ShadowColor = new Color(0, 0, 0, .38f);
        frame.ShadowSize = 16;
        panel.AddThemeStyleboxOverride("panel", frame);
        center.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        panel.AddChild(column);

        var heading = Row(column);
        var mark = new Control { CustomMinimumSize = new Vector2(28, 28), MouseFilter = Control.MouseFilterEnum.Ignore };
        mark.Draw += () =>
        {
            float y = mark.Size.Y / 2;
            for (int x = 3; x <= 13; x += 10)
                mark.DrawPolyline([new(x, y - 8), new(x + 8, y), new(x, y + 8)], Gold, 3, true);
        };
        heading.AddChild(mark);
        heading.AddChild(Stretch(Caption("游戏倍速", 21, Text)));
        _close = MakeButton("", Hide, 31, 14);
        heading.AddChild(_close);

        var line = Row(column);
        _value.CustomMinimumSize = new Vector2(110, 46);
        line.AddChild(_value);
        _status.HorizontalAlignment = HorizontalAlignment.Right;
        line.AddChild(Stretch(_status));

        var presets = new GridContainer { Columns = 4 };
        presets.AddThemeConstantOverride("h_separation", 8);
        presets.AddThemeConstantOverride("v_separation", 8);
        column.AddChild(presets);
        foreach (int n in new[] { 1, 2, 3, 5, 10, 20, 50, 100 })
        {
            var choice = MakeButton($"{n}×", () => Select(n), 40, 17);
            choice.ToggleMode = true;
            _choices.Add(n, choice);
            presets.AddChild(Stretch(choice));
        }

        var fine = Row(column);
        fine.AddChild(MakeButton("−", () => Select(_settings.Speed - 1), 34, 19));
        _slider = new HSlider
        {
            MinValue = 1, MaxValue = SpeedSession.Max, Step = 1, Value = 1, Scrollable = false,
            FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0, 22)
        };
        _slider.AddThemeStyleboxOverride("slider", Box(new Color("364957"), 3, 0, 3));
        _slider.AddThemeStyleboxOverride("grabber_area", Box(Gold, 3, 0, 3));
        _slider.AddThemeStyleboxOverride("grabber_area_highlight", Box(Gold, 3, 0, 3));
        _slider.ValueChanged += value => Select((int)value);
        fine.AddChild(Stretch(_slider));
        fine.AddChild(MakeButton("+", () => Select(_settings.Speed + 1), 34, 19));

        column.AddChild(new ColorRect { Color = new Color("30414d"), CustomMinimumSize = new Vector2(0, 1) });
        Button Option(string id, string title, Action toggle)
        {
            var row = Row(column);
            row.AddChild(Stretch(Caption(title, 15, Text)));
            var b = MakeButton("", toggle, 32, 14);
            b.CustomMinimumSize = new Vector2(100, 32);
            b.ToggleMode = true;
            b.Name = id;
            row.AddChild(b);
            return b;
        }
        _offline = Option("OfflineToggle", "离线使用相同倍速", () => change(_settings with { Offline = !_settings.Offline }));
        _uncap = Option("UncapToggle", "取消离线时长上限", () => change(_settings with { Uncapped = !_settings.Uncapped }));
        _combat = Option("CombatToggle", "战斗加速（含离线）", () => change(_settings with { Combat = !_settings.Combat }));
        column.AddChild(_note);
        _reset = MakeButton("", () => Select(1), 38, 15);
        column.AddChild(_reset);

        // Non-interactive indicator leaves the game's own controls usable.
        var bottom = new MarginContainer { Theme = theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        bottom.AddThemeConstantOverride("margin_bottom", 10);
        _layer.AddChild(bottom);
        bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var badge = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkEnd,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, Visible = false
        };
        badge.AddThemeStyleboxOverride("panel", Box(new Color("121b24ed"), 8, 12, 5, new Color("82693c")));
        bottom.AddChild(badge);
        badge.AddChild(_badge);
        _badgeHost = badge;
        tree.Root.AddChild(_layer);
    }

    public void Toggle()
    {
        _shade.Visible = !_shade.Visible;
        _badgeHost.Visible = !_shade.Visible && _settings.Speed > 1;
    }

    public void Hide()
    {
        _shade.Visible = false;
        _badgeHost.Visible = _settings.Speed > 1;
    }

    public void Remove() => _layer.QueueFree();

    public void Update(SpeedSettings settings, bool limited, bool blocked, bool saved, string toggleKey, string resetKey)
    {
        _settings = settings;
        int speed = settings.Speed;
        static void ShowOption(Button b, bool on, string label)
        {
            b.SetPressedNoSignal(on);
            b.Text = on ? label : "关";
        }
        ShowOption(_offline, settings.Offline, $"开  {speed}×");
        ShowOption(_combat, settings.Combat, $"开  {speed}×");
        ShowOption(_uncap, settings.Uncapped, "开");
        _note.Text = (!saved ? "设置未保存，仅本次有效。" : settings.Uncapped
            ? "离线越久，结算耗时越长，可在结算时停止追加。" : "离线时长乘以倍率后，仍受角色的上限限制。")
            + "\n" + (settings.Combat ? "敌人攻击和食物消耗也会加速，请留意血量。" : "战斗时全局按 1× 运行，结束后恢复所选倍率。");
        _value.Text = $"{speed}×";
        _status.Text = speed == 1 ? "正常速度" : blocked ? "战斗中 · 实际 1×" :
            limited ? "负载较高，实际速度已降低" : "加速中";
        _status.AddThemeColorOverride("font_color", limited ? Gold : Teal);
        _slider.SetValueNoSignal(speed);
        foreach (var (n, button) in _choices) button.SetPressedNoSignal(speed == n);
        _close.Text = toggleKey == "" ? "关闭" : $"关闭  {toggleKey}";
        _reset.Text = resetKey == "" ? "恢复 1×" : $"恢复 1×    {resetKey}";
        _badge.Text = (blocked ? $"战斗 1×  ·  战后 {speed}×" : limited ? $"目标 {speed}×  ·  已限速" : $"加速  {speed}×")
            + (resetKey == "" ? "" : $"    {resetKey} 恢复");
        _badgeHost.Visible = !_shade.Visible && speed > 1;
    }

    private static StyleBoxFlat Box(Color bg, int radius, int x, int y, Color? border = null)
    {
        var box = new StyleBoxFlat
        {
            BgColor = bg, BorderColor = border ?? bg, ContentMarginLeft = x, ContentMarginRight = x,
            ContentMarginTop = y, ContentMarginBottom = y
        };
        box.SetCornerRadiusAll(radius);
        if (border.HasValue) box.SetBorderWidthAll(1);
        return box;
    }

    private static T Stretch<T>(T control) where T : Control
    {
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return control;
    }

    private static HBoxContainer Row(Control parent)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        parent.AddChild(row);
        return row;
    }

    private static Label Caption(string text, int size, Color color)
    {
        var label = new Label
        {
            Text = text, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    internal static Button MakeButton(string text, Action action, int height, int size)
    {
        var b = new Button
        {
            Text = text, FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            CustomMinimumSize = new Vector2(38, height)
        };
        b.AddThemeFontSizeOverride("font_size", size);
        b.AddThemeStyleboxOverride("normal", Box(new Color("223342"), 7, 10, 3));
        b.AddThemeStyleboxOverride("hover", Box(new Color("344c60"), 7, 10, 3));
        b.AddThemeStyleboxOverride("pressed", Box(Gold, 7, 10, 3));
        b.AddThemeStyleboxOverride("hover_pressed", Box(new Color("ffda92"), 7, 10, 3));
        b.AddThemeColorOverride("font_color", Text);
        b.AddThemeColorOverride("font_hover_color", Colors.White);
        b.AddThemeColorOverride("font_pressed_color", Ink);
        b.AddThemeColorOverride("font_hover_pressed_color", Ink);
        b.Pressed += action;
        return b;
    }
}
