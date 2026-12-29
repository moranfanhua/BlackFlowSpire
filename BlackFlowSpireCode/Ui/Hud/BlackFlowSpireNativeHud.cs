using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Squads.Runtime;
using BlackFlowSpire.Ui.Battle;
using BlackFlowSpire.Ui.Collectibles;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Map;
using BlackFlowSpire.Ui.Shop;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Hud;

// Keep the original HUD state on its owning run scene, including across
// native room/overlay animations that attempt to show these controls again.
internal partial class BlackFlowSpireNativeHud(NGlobalUi globalUi, RunState state) : Control
{
    private const string ControllerName = "BlackFlowSpireNativeHud";
    private RunState _state = state;
    private Control[] _items = [];
    private bool[] _originalVisibility = [];
    private bool? _originalDebugVisibility;
    private Control _view = null!;
    private TextureRect _floorTitle = null!;
    private Control _hopeBar = null!;
    private Label _targetLife = null!;
    private Label _maxTargetLife = null!;
    private TextureRect _shield = null!;
    private Label _shieldCount = null!;
    private Label _level = null!;
    private Label _experience = null!;
    private Label _experienceGoal = null!;
    private TextureProgressBar _experienceRing = null!;
    private TextureRect _levelArrow = null!;
    private Label _gold = null!;
    private int _goldFontSize;
    private Control _topiaIconSlot = null!;
    private Button _topiaHotspot = null!;
    private Control _topiaWindow = null!;
    private string? _shownTopiaKey;
    private (int Region, int Life, int MaxLife, int Shield, BlackFlowSpireHope Hope, int Experience, int Gold)? _shown;
    private bool _suppressed;
    private bool _updating;
    private bool _disposed;

    public static void Attach(NGlobalUi globalUi, RunState state)
    {
        if (globalUi.GetNodeOrNull<BlackFlowSpireNativeHud>(ControllerName) is { } existing)
        {
            existing._updating = true;
            existing.Restore();
            existing._state = state;
            existing._shown = null;
            existing._updating = false;
            existing.Refresh();
            return;
        }
        if (BlackFlowSpireGenerationService.IsEnabled(state))
            globalUi.AddChild(new BlackFlowSpireNativeHud(globalUi, state) { Name = ControllerName });
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(new BlackFlowSpireShopClaims(_state));
        _items = [globalUi.TopBar, globalUi.RelicInventory];
        foreach (var item in _items) item.VisibilityChanged += Refresh;
        _view = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Ui/BlackFlowSpireTopBar.tscn").Instantiate<Control>();
        _view.ZIndex = Math.Max(0, globalUi.MapScreen.ZIndex);
        AddChild(_view);
        var collectibles = _view.GetNode<Button>("Canvas/Collectibles");
        collectibles.Pressed += () => BlackFlowSpireCollectibleScreen.Open(_state);
        _floorTitle = _view.GetNode<TextureRect>("Canvas/Region/FloorTitle");
        _hopeBar = _view.GetNode<Control>("Canvas/Hope");
        _targetLife = _view.GetNode<Label>("Canvas/LifeValue/Current");
        _maxTargetLife = _view.GetNode<Label>("Canvas/LifeValue/Maximum");
        _shield = _view.GetNode<TextureRect>("Canvas/Shield");
        _shieldCount = _shield.GetNode<Label>("Count");
        _level = _view.GetNode<Label>("Canvas/Level");
        _experience = _view.GetNode<Label>("Canvas/Experience/Current");
        _experienceGoal = _view.GetNode<Label>("Canvas/Experience/Maximum");
        _experienceRing = _view.GetNode<TextureProgressBar>("Canvas/ExpFill");
        _levelArrow = _view.GetNode<TextureRect>("Canvas/LevelArrow");
        _gold = _view.GetNode<Label>("Canvas/Gold");
        _goldFontSize = _gold.GetThemeFontSize("font_size");
        _topiaIconSlot = _view.GetNode<Control>("Canvas/Region/WeatherIconSlot");
        _topiaHotspot = _view.GetNode<Button>("Canvas/WeatherHotspot");
        _topiaWindow = TopiaUi.CreateHudWindow(_view);
        _topiaHotspot.Pressed += () => _topiaWindow.Call("toggle_window");
        _view.GetNode<Button>("Canvas/LifeHotspot").Pressed += () => ShowStatus(false);
        _view.GetNode<Button>("Canvas/LevelHotspot").Pressed += () => ShowStatus(true);
        void RefreshText()
        {
            _view.Call("close_status");
            ModLocalization.BindStaticText(_view);
            collectibles.TooltipText = BlackFlowSpireText.Get("UI.COLLECTIBLES.title");
            _shownTopiaKey = null;
        }
        RefreshText();
        ModLocalization.RefreshWithLocale(this, RefreshText);
        Refresh();
    }

    public override void _Process(double delta) => Refresh();

    private void Refresh()
    {
        if (_disposed || _updating || _gold == null) return;
        _updating = true;
        try
        {
            if (ReferenceEquals(BlackFlowSpireRuntime.State, _state) && BlackFlowSpireGenerationService.IsEnabled(_state))
            {
                if (!_suppressed)
                {
                    _originalVisibility = _items.Select(item => item.Visible).ToArray();
                    _suppressed = true;
                }
                foreach (var item in _items)
                    if (GodotObject.IsInstanceValid(item) && item.Visible) item.Hide();
            }
            else Restore();

            var mapOpen = globalUi.MapScreen.IsOpen;
            var recruiting = Rewards.BlackFlowSpireRecruitScreen.IsOpen(GetTree());
            if (_suppressed && (mapOpen || recruiting))
            {
                _originalDebugVisibility ??= globalUi.DebugInfo.Visible;
                globalUi.DebugInfo.Hide();
            }
            else RestoreDebugInfo();

            _view.Visible = _suppressed && BlackFlowSpireRuntime.CanContinueRun
                && !recruiting
                && !SquadService.Opening(_state)
                && !CombatManager.Instance.IsInProgress && !globalUi.SubmenuStack.Stack.SubmenusOpen
                && NModalContainer.Instance?.OpenModal is null or BlackFlowSpireMovementModeScreen
                && (mapOpen || BlackFlowSpireBattleSettlementScreen.LootIsOpen
                    || (globalUi.Overlays.ScreenCount == 0 && !globalUi.CapstoneContainer.InUse));
            if (_view.Visible) RefreshValues();
        }
        finally { _updating = false; }
    }

    private void ShowStatus(bool level)
    {
        if (!level)
        {
            var (life, maximum, shield) = BlackFlowSpireGenerationService.GetTargetLife(_state);
            _view.Call("show_status", false, BlackFlowSpireText.Get("UI.STATUS.life_detail",
                ("Life", life), ("Max", maximum), ("Shield", shield)));
            return;
        }

        var experience = BlackFlowSpireGenerationService.GetCommandExperience(_state);
        var current = CommandLevel.FromExperience(experience);
        if (current.ExperienceToNext == 0) return;
        var remaining = current.ExperienceToNext - current.Experience;
        var next = CommandLevel.FromExperience(experience + remaining);
        var text = BlackFlowSpireText.Get("UI.STATUS.level_detail", ("Level", next.Level),
            ("Exp", remaining), ("Hope", next.HopeEarned - current.HopeEarned));
        if (next.HandSizeBonus > current.HandSizeBonus)
            text += "\n" + BlackFlowSpireText.Get("UI.STATUS.hand_bonus", ("Count", next.HandSizeBonus - current.HandSizeBonus));
        _view.Call("show_status", true, text);
    }

    private void RefreshValues()
    {
        var map = BlackFlowSpireGenerationService.GetOrGenerate(_state);
        var region = map.IsPortal ? 0 : MapAssets.RegionNumber(_state.CurrentActIndex);
        var (life, maxLife, shield) = BlackFlowSpireGenerationService.GetTargetLife(_state);
        var hope = BlackFlowSpireGenerationService.GetHopeStatus(_state);
        var experience = BlackFlowSpireGenerationService.GetCommandExperience(_state);
        var gold = LocalContext.GetMe(_state)?.Gold ?? 0;
        if (_shown?.Region != region)
            _floorTitle.Texture = MapAssets.Texture($"res://BlackFlowSpire/Images/Ui/TopBar/zone-{region}.png");
        if (_shown?.Life != life) _targetLife.Text = life.ToString();
        if (_shown?.MaxLife != maxLife) _maxTargetLife.Text = $"/{maxLife}";
        if (_shown?.Shield != shield)
        {
            _shieldCount.Text = shield.ToString();
            _shield.Visible = shield > 0;
        }
        if (_shown?.Hope != hope) _hopeBar.Call("set_hope", hope.Balance, hope.Maximum, _shown.HasValue);
        if (_shown?.Experience != experience)
        {
            var command = CommandLevel.FromExperience(experience);
            var hasNextLevel = command.ExperienceToNext > 0;
            _level.Text = command.Level.ToString();
            _experience.Text = hasNextLevel ? command.Experience.ToString() : "";
            _experienceGoal.Text = hasNextLevel ? $"/{command.ExperienceToNext}" : "";
            _experienceRing.Value = hasNextLevel ? (double)command.Experience / command.ExperienceToNext : 1;
            _levelArrow.Visible = hasNextLevel;
            _view.GetNode<Button>("Canvas/LevelHotspot").Visible = hasNextLevel;
        }
        if (_shown?.Gold != gold) SetCounterText(_gold, gold, _goldFontSize);
        var topiaKey = $"{map.ActIndex}|{map.IsPortal}|{map.Topia?.PractopiaId}|{map.Topia?.SubPractopiaId}|{map.Topia?.Cleared}|{map.Topia?.TopiaStep}|{string.Join(',', map.Utopias)}";
        if (_shownTopiaKey != topiaKey)
        {
            TopiaUi.BindTopBarAndWindow(_topiaIconSlot, _topiaHotspot, _topiaWindow, map);
            _shownTopiaKey = topiaKey;
        }
        _shown = (region, life, maxLife, shield, hope, experience, gold);
    }

    private static void SetCounterText(Label label, int value, int normalFontSize)
    {
        label.Text = value.ToString();
        var width = label.GetThemeFont("font").GetStringSize(label.Text, fontSize: normalFontSize).X;
        var fontSize = (int)Math.Floor(normalFontSize * Math.Min(1f, label.Size.X / width));
        label.AddThemeFontSizeOverride("font_size", Math.Max(1, fontSize));
    }

    private void Restore()
    {
        RestoreDebugInfo();
        if (!_suppressed) return;
        _suppressed = false;
        for (var index = 0; index < _items.Length; index++)
            if (GodotObject.IsInstanceValid(_items[index]) && !_items[index].IsQueuedForDeletion())
                _items[index].Visible = _originalVisibility[index];
    }

    private void RestoreDebugInfo()
    {
        if (_originalDebugVisibility is not { } visible) return;
        _originalDebugVisibility = null;
        if (GodotObject.IsInstanceValid(globalUi.DebugInfo) && !globalUi.DebugInfo.IsQueuedForDeletion())
            globalUi.DebugInfo.Visible = visible;
    }

    public override void _ExitTree()
    {
        _disposed = true;
        foreach (var item in _items)
            if (GodotObject.IsInstanceValid(item)) item.VisibilityChanged -= Refresh;
        Restore();
    }
}
