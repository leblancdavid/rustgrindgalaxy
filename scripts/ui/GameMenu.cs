#nullable enable
using Godot;
using System;
using System.Linq;

public partial class GameMenu : CanvasLayer
{
    private const string TitleScene = "res://scenes/ui/GameMenu.tscn";
    private const string ShipScene = "res://scenes/game/MissionTerminal.tscn";
    private readonly VBoxContainer _page = new() { CustomMinimumSize = new(520,0) };
    private GameState _state = null!;
    private GameSettings Settings => _state.Settings;
    private Label _message = null!;
    private Texture2D _portrait = null!;
    private Action? _back;
    private bool _pause, _waitingForRelease;
    private int _capture = -1;
    private Key[] _draft = Array.Empty<Key>();
    private JoyButton[] _padDraft = Array.Empty<JoyButton>();
    private bool _padPage;
    private readonly Button[] _bindings = new Button[GameSettings.Controls.Length];

    public static void Pause(Node scene)
    {
        scene.GetTree().Paused = true;
        scene.AddChild(new GameMenu { _pause = true, _waitingForRelease = true, Name = "PauseMenu" });
    }

    public override void _Ready()
    {
        Layer = 100;
        ProcessMode = ProcessModeEnum.Always;
        _state = GetNode<GameState>("/root/GameState");
        var shade = new ColorRect { Color = new Color(new Color("080f1c"), _pause ? .91f : 1f) };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (!_pause) MenuArt.Backdrop(shade);
        var center = new CenterContainer { Theme = GameUi.Create() };
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var layout = new HBoxContainer();
        center.AddChild(layout);
        layout.AddThemeConstantOverride("separation",30);
        _portrait = RiderModel.Portrait(shade,true);
        layout.AddChild(MenuArt.Cover(_portrait));
        var frame = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        GameUi.Frame(frame);
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_"+side,16);
        layout.AddChild(frame);
        frame.AddChild(margin);
        margin.AddChild(_page);
        _page.AddThemeConstantOverride("separation",7);
        Home();
    }

    private void Page(string title, string message, Action? back)
    {
        foreach (Node node in _page.GetChildren())
        {
            _page.RemoveChild(node);
            node.QueueFree();
        }
        _back = back;
        var heading = GameUi.Heading(title.ToUpperInvariant(),23);
        heading.Draw += () => GameUi.Stripes(heading,new(heading.Size.X-45,22),5,GameUi.Rust);
        _page.AddChild(heading);
        _message = new Label { Text = message,
            VerticalAlignment = VerticalAlignment.Center, Modulate = new("ffda96"),
            CustomMinimumSize = new(0,40), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _page.AddChild(_message);
    }

    private Button Add(string text, Action press, bool focus = false, Container? parent = null)
    {
        var button = new Button { Text = text, CustomMinimumSize = new(0,parent == null ? 39 : 34), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Alignment = parent == null ? HorizontalAlignment.Left : HorizontalAlignment.Center };
        if (parent == null) MenuArt.Action(button);
        button.Pressed += () => _state.Sounds.Play(GameAudio.Cue.Click);
        button.Pressed += press;
        (parent ?? _page).AddChild(button);
        if (focus) button.GrabFocus();
        return button;
    }

    private void Home()
    {
        if (_pause)
        {
            bool riding = _state.ActiveMission != null;
            string info = GetParent() is World w ? $"{w.Objective()}   ·   {w.GetTotalCollectedMinerals()} minerals   ·   {w.ScrapCollected} scrap" :
                Campaign.Title(_state.Data);
            Page("Paused", $"Slot {_state.Slot}   /   {info}", Resume);
            Add("Resume   [Esc]", Resume, true);
            Add("Settings", Options);
            if (riding) Add("Abandon mission", () => Leave("Return to ship",ShipScene));
            else Add("Save game", () => _message.Text = _state.SaveCampaign() ? $"Saved to slot {_state.Slot}." : _state.SaveError);
            Add("Save and return to title", () => Leave("Return to title",TitleScene));
            Add("Save and exit", () => Leave("Exit game",null));
            return;
        }
        var (latest,preview) = Enumerable.Range(1,3).Select(i => (i,save: _state.Preview(i))).MaxBy(pair => pair.save.Time);
        bool saved = preview.Time > 0;
        Page("Main menu", saved ? $"Slot {latest}   /   {preview.Summary}" : "Start a campaign to explore the first sector.", null);
        if (saved) Add("Continue", () => Start(latest,false,preview.Time), true);
        Add("New game", () => Slots(true), !saved);
        Add("Load game", () => Slots(false));
        Add("Settings", Options);
        Add("Exit game", () => GetTree().Quit());
    }

    private void Slots(bool create)
    {
        Page(create ? "New game" : "Load game", create ? "Choose a slot. Progress saves automatically." : "Choose a campaign to resume aboard ship.",Home);
        Button? first = null;
        for (int i = 1; i <= 3; i++)
        {
            int slot = i;
            var preview = _state.Preview(slot);
            var button = Add($"Slot {slot}     /     {preview.Summary}", () =>
            {
                if (!create || preview.Time == 0) { Start(slot,create,preview.Time); return; }
                Page($"Replace slot {slot}?", "This starts a new campaign. A backup of this save will be kept in the game data folder.", () => Slots(true));
                Add("Cancel", () => Slots(true), true);
                Add("Replace and start", () => Start(slot,true,preview.Time));
            });
            button.Disabled = preview.Time < 0 || (!create && preview.Time == 0);
            if (!button.Disabled && (!create || preview.Time == 0)) first ??= button;
        }
        var back = Add("Back   [Esc]", Home);
        (first ?? back).GrabFocus();
    }

    private void Start(int slot, bool create, long expectedTime)
    {
        if (_state.OpenSlot(slot,create,expectedTime))
        {
            if (create) OpeningSequence.Play(this, () => GetTree().ChangeSceneToFile(ShipScene),_portrait);
            else GetTree().ChangeSceneToFile(ShipScene);
        }
        else _message.Text = _state.SaveError.Length > 0 ? _state.SaveError : "Could not open or back up this slot. Choose another.";
    }

    private void Leave(string action, string? scene)
    {
        bool abandon = _state.ActiveMission != null;
        Page(action + "?", abandon ? "Leaving counts as a failed mission. Unextracted cargo will be lost. Your campaign will be saved." :
            $"Save your progress to slot {_state.Slot} before leaving?",Home);
        Add("Cancel", Home, true);
        Add(abandon ? $"Abandon mission and {action.ToLowerInvariant()}" : "Save and continue", () =>
        {
            if (!_state.SaveCampaign(abandon)) { _message.Text = _state.SaveError; return; }
            GetTree().Paused = false;
            if (scene == null) GetTree().Quit();
            else GetTree().ChangeSceneToFile(scene);
        });
    }

    private void Resume()
    {
        GetTree().Paused = false;
        if (GetParent() is MissionTerminal terminal) terminal.RefreshHints();
        if (GetParent() is World world) world.HudLayer.GetNode<ModuleBar>("ModuleBar").QueueRedraw();
        QueueFree();
    }

    private void Options()
    {
        Page("Settings","Changes apply to all campaigns.",Home);
        Add("Controls",Controls,true);
        Add("Controller",() => Bindings(true));
        Add("Graphics and audio",Display);
        Add("Sound and accessibility",Comfort);
        Add("Back   [Esc]",Home);
    }

    private void Display()
    {
        Page("Graphics and audio","Window size fits your desktop. Lower 3D scale for better performance.",Options);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("v_separation",6);
        _page.AddChild(grid);
        OptionButton Choice(string title, string[] items, int selected)
        {
            grid.AddChild(new Label { Text = title, CustomMinimumSize = new(280,0) });
            var option = new OptionButton { CustomMinimumSize = new(0,34), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            grid.AddChild(option);
            foreach (string item in items) option.AddItem(item);
            option.Select(selected);
            return option;
        }
        var mode = Choice("Display mode",new[] {"Windowed","Fullscreen","Exclusive fullscreen"},Settings.Mode);
        var size = Choice("Window size",GameSettings.Sizes.Select(s => $"{s.X} × {s.Y}").ToArray(),Settings.Resolution);
        size.Disabled = mode.Selected != 0;
        mode.ItemSelected += i => size.Disabled = i != 0;
        var sync = Choice("Vertical sync",new[] {"Off","On"},Settings.Vsync ? 1 : 0);
        var fps = Choice("Frame limit",GameSettings.Limits.Select(n => n == 0 ? "Unlimited" : $"{n} FPS").ToArray(),Settings.Limit);
        var aa = Choice("3D anti-aliasing",new[] {"Off","2× MSAA","4× MSAA","8× MSAA"},Settings.Samples);
        var scale = Choice("3D render scale",GameSettings.Scales.Select(n => $"{n}%").ToArray(),Settings.RenderScale);
        var volume = new Label();
        var slider = new HSlider { Value = Settings.Volume, Step = 1, CustomMinimumSize = new(0,32) };
        grid.AddChild(volume);
        grid.AddChild(slider);
        volume.Text = $"Master volume   {slider.Value}%";
        slider.ValueChanged += n => volume.Text = $"Master volume   {n}%";
        mode.GrabFocus();
        var actions = new HBoxContainer();
        _page.AddChild(actions);
        Add("Restore defaults", () =>
        {
            mode.Select(1);
            size.Select(1);
            size.Disabled = true;
            sync.Select(1);
            fps.Select(0);
            aa.Select(2);
            scale.Select(4);
            slider.Value = 100;
            _message.Text = "Apply to save defaults.";
        },false,actions);
        Add("Apply", () =>
        {
            Settings.Mode = mode.Selected;
            Settings.Resolution = size.Selected;
            Settings.Vsync = sync.Selected == 1;
            Settings.Limit = fps.Selected;
            Settings.Samples = aa.Selected;
            Settings.RenderScale = scale.Selected;
            Settings.Volume = (int)slider.Value;
            _message.Text = Settings.SaveDisplay() ? "Settings saved." : "Applied for this session only. Could not write settings.";
        },false,actions);
        Add("Back   [Esc]",Options);
    }

    private void Comfort()
    {
        Page("Sound and accessibility","Adjust the mix and ride assists. Apply to save.",Options);
        var grid = new GridContainer { Columns = 2 };
        _page.AddChild(grid);
        var mix = (int[])Settings.Mix.Clone();
        for (int i=0;i<mix.Length;i++)
        {
            int index = i;
            var label = new Label { Text = $"{GameSettings.Buses[i]}   {mix[i]}%", CustomMinimumSize = new(245,30) };
            var slider = new HSlider { Value = mix[i], CustomMinimumSize = new(240,30) };
            grid.AddChild(label);
            grid.AddChild(slider);
            if (i == 0) slider.GrabFocus();
            slider.ValueChanged += n => { mix[index]=(int)n; label.Text = $"{GameSettings.Buses[index]}   {n}%"; };
        }
        CheckBox Toggle(string name, bool value)
        {
            var box = new CheckBox { Text = name, ButtonPressed = value };
            grid.AddChild(box);
            return box;
        }
        var numbers = Toggle("Damage numbers",Settings.Numbers);
        var flash = Toggle("Reduce impact flashes",Settings.ReducedFlash);
        var motion = Toggle("Steady camera and reduce motion",Settings.ReducedMotion);
        var rumble = Toggle("Controller vibration",Settings.Vibration);
        var hints = Toggle("Ride lessons",Settings.Hints);
        var contrast = Toggle("Highlight rails",Settings.Contrast);
        Add("Apply",() =>
        {
            Settings.Numbers = numbers.ButtonPressed;
            Settings.ReducedFlash = flash.ButtonPressed;
            Settings.ReducedMotion = motion.ButtonPressed;
            Settings.Vibration = rumble.ButtonPressed;
            Settings.Hints = hints.ButtonPressed;
            Settings.Contrast = contrast.ButtonPressed;
            mix.CopyTo(Settings.Mix,0);
            _message.Text = Settings.SaveComfort() ? "Settings saved." : "Settings applied for this session only.";
        });
        Add("Back   [Esc]",Options);
    }

    private void Controls() => Bindings(false);
    private void Bindings(bool pad)
    {
        _padPage = pad;
        Page(pad ? "Controller" : "Controls",pad ? "Select an action and press a button to swap. B cancels." :
            "Select an action and press a key. Shared keys swap. Esc cancels.",Options);
        _draft = (Key[])Settings.Keys.Clone();
        _padDraft = (JoyButton[])Settings.Buttons.Clone();
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation",16);
        grid.AddThemeConstantOverride("v_separation",6);
        _page.AddChild(grid);
        for (int i = 0; i < _draft.Length; i++)
        {
            int index = i;
            _bindings[i] = Add("", () =>
            {
                _capture = index;
                _message.Text = $"Press a {(pad ? "button" : "key")} for {GameSettings.Controls[index].Label}. Esc cancels.";
            },i == 0,grid);
        }
        RefreshKeys();
        var row = new HBoxContainer();
        _page.AddChild(row);
        Add("Restore defaults", () => { if (pad) _padDraft = GameSettings.PadDefaults(); else _draft = GameSettings.Defaults(); RefreshKeys(); _message.Text = "Apply to save defaults."; },false,row);
        Add("Apply", () => _message.Text = Settings.Bind((Key[])_draft.Clone(),(JoyButton[])_padDraft.Clone()) ? "Controls saved." : "Could not save. Controls apply this session.",false,row);
        Add("Back   [Esc]",Options);
    }

    private void RefreshKeys()
    {
        for (int i = 0; i < _draft.Length; i++)
            _bindings[i].Text = $"{GameSettings.Controls[i].Label}    [ {(_padPage ? Settings.ButtonName(_padDraft[i]) : GameSettings.KeyName(_draft[i]))} ]";
    }

    public override void _Input(InputEvent e)
    {
        if (_capture < 0) return;
        GetViewport().SetInputAsHandled();
        if (e is InputEventMouseButton { Pressed: true } || e.IsActionPressed("ui_cancel"))
        {
            _capture = -1;
            _waitingForRelease = true;
            _message.Text = "Binding cancelled.";
            return;
        }
        if (_padPage)
        {
            if (e is not InputEventJoypadButton { Pressed:true } button) return;
            int swap = Array.IndexOf(_padDraft,button.ButtonIndex);
            if (swap < 0) { _message.Text = "Reserved button. Choose a listed button."; return; }
            (_padDraft[swap],_padDraft[_capture]) = (_padDraft[_capture],_padDraft[swap]);
            _capture = -1;
            RefreshKeys();
            _message.Text = "Apply to save your changes.";
            return;
        }
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (!GameSettings.Allowed(key.Keycode)) { _message.Text = "Unsupported or reserved key. Try another or press Esc."; return; }
        int other = Array.IndexOf(_draft,key.Keycode);
        if (other >= 0) _draft[other] = _draft[_capture];
        _draft[_capture] = key.Keycode;
        _capture = -1;
        RefreshKeys();
        _message.Text = "Apply to save your changes.";
    }

    public override void _Process(double delta)
    {
        if (_pause && GetParent() is World ride) ride.Player.Diagnostics?.Menu(delta);
        if (_waitingForRelease) { _waitingForRelease = Input.IsActionPressed("ui_cancel"); return; }
        if (_capture < 0 && Input.IsActionJustPressed("ui_cancel")) _back?.Invoke();
    }
}
