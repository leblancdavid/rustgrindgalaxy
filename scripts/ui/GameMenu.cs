#nullable enable
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class GameMenu : CanvasLayer
{
    private const string TitleScene = "res://scenes/ui/GameMenu.tscn";
    private const string ShipScene = "res://scenes/game/MissionTerminal.tscn";
    private readonly ColorRect _shade = new();
    private readonly VBoxContainer _page = new();
    private readonly List<MenuAction> _actions = new();
    private OverdriveMenu _display = null!;
    private CenterContainer? _center;
    private MarginContainer? _frame;
    private Label _heading = null!;
    private bool _simple, _originalFrame;
    private GameState _state = null!;
    private GameSettings Settings => _state.Settings;
    private Label _message = null!;
    private Texture2D? _portrait;
    private Texture2D Portrait => _portrait ??= RiderModel.Portrait(_shade,true);
    private Action? _back;
    private bool _pause, _backPressed;
    private Button? _apply;
    private Button? _nextTrack;
    private Action<int>? _switchTab;
    private int _capture = -1;
    private Key[] _draft = Array.Empty<Key>();
    private JoyButton[] _padDraft = Array.Empty<JoyButton>();
    private bool _padPage;
    private readonly Label[] _bindings = new Label[GameSettings.Controls.Length];

    public static void Pause(Node scene)
    {
        scene.GetTree().Paused = true;
        scene.AddChild(new GameMenu { _pause = true, Name = "PauseMenu" });
    }

    public override void _Ready()
    {
        Layer = 100;
        ProcessMode = ProcessModeEnum.Always;
        _state = GetNode<GameState>("/root/GameState");
        _shade.Theme = GameUi.Create();
        AddChild(_shade);
        _shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (!_pause) MenuArt.Backdrop(_shade);
        UsePreviewDisplay();
        _display ??= new OverdriveMenu();
        _display.Settings = Settings;
        _shade.AddChild(_display);
        _display.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _display.AddChild(_page);
        _page.AddThemeConstantOverride("separation",7);
        Home();
    }

    // The F6 comparison in tools/ is excluded from release builds.
    partial void UsePreviewDisplay();
    partial void OriginalFrame(PanelContainer frame);

    // The settings grid and the debug comparison share a wider layout.
    private void CreateFrame()
    {
        _originalFrame = _simple;
        _center = new CenterContainer();
        _shade.AddChild(_center);
        _center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var layout = new HBoxContainer();
        _center.AddChild(layout);
        layout.AddThemeConstantOverride("separation",30);
        layout.AddChild(MenuArt.Cover(Portrait,_originalFrame));
        var frame = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        if (_originalFrame) OriginalFrame(frame);
        else GameUi.Frame(frame);
        _frame = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            _frame.AddThemeConstantOverride("margin_"+side,16);
        layout.AddChild(frame);
        frame.AddChild(_frame);
    }

    private void LayoutPage()
    {
        bool framed = !_simple || _display.Framed;
        if (framed && (_center == null || _originalFrame != _simple))
        {
            if (_center != null)
            {
                _page.Reparent(_display,false);
                _center.QueueFree();
            }
            CreateFrame();
        }
        if (_center != null) _center.Visible = framed;
        _display.Visible = !framed;
        _shade.Color = new Color(new Color("080f1c"),!_pause ? 1 : framed ? .91f : _display.PauseShade);
        Control host = framed ? _frame! : _display;
        if (_page.GetParent() != host) _page.Reparent(host,false);
        _heading.Visible = framed;
        _page.CustomMinimumSize = new(framed ? 520 : 390,0);
        _message.Modulate = framed ? GameUi.Muted : _display.MessageInk;
        if (!framed)
        {
            _display.SetPage(_heading.Text,_pause,_back != null,_pause && !_display.PausePortrait ? null : Portrait);
            _page.Position = _display.ListOrigin;
        }
        foreach (var row in _actions) row.SetFramed(framed);
        if (_nextTrack != null) _nextTrack.Position = _display.RadioOrigin;
        _page.ResetSize();
    }

    private Action BackTo(Action parent)
    {
        int index = _actions.FindIndex(action => action.Button.HasFocus());
        return () =>
        {
            parent();
            if (index >= 0 && index < _actions.Count && !_actions[index].Button.Disabled)
                _actions[index].Button.GrabFocus();
        };
    }

    private void Page(string title, string message, Action? back, bool simple = true)
    {
        foreach (Node node in _page.GetChildren())
        {
            _page.RemoveChild(node);
            node.QueueFree();
        }
        _actions.Clear();
        _nextTrack?.QueueFree();
        _nextTrack = null;
        _apply = null;
        _switchTab = null;
        _simple = simple;
        _back = back;
        _heading = simple ? GameUi.Heading(title.ToUpperInvariant(),23) : GameUi.Title(title,24);
        _page.AddChild(_heading);
        _message = new Label { Text = message,
            VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = new(0,40), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _page.AddChild(_message);
        LayoutPage();
    }

    private Button Add(string text, Action press, bool focus = false, Container? parent = null,
        string? detail = null, MenuWarning warning = MenuWarning.None)
    {
        var button = new Button { Text = text, CustomMinimumSize = new(0,parent == null ? 39 : 34), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Alignment = _simple ? HorizontalAlignment.Left : HorizontalAlignment.Center };
        button.Pressed += () => _state.Sounds.Play(GameAudio.Cue.Click);
        button.Pressed += press;
        (parent ?? _page).AddChild(button);
        if (_simple && parent == null)
        {
            var row = new MenuAction(button,text,detail,warning,_actions.Count+1);
            _actions.Add(row);
            row.Attach(_display);
        }
        if (focus) button.GrabFocus();
        if (_simple) button.FocusEntered += () => _state.Sounds.Play(GameAudio.Cue.Focus);
        return button;
    }

    private Button SettingsActions(Action apply, Action defaults)
    {
        var row = new HBoxContainer();
        _page.AddChild(row);
        var restore = Add("Restore defaults",defaults,parent:row);
        var save = _apply = Add("Apply",apply,parent:row);
        GameUi.Primary(save);
        GameUi.FollowInput(save,Settings,() => save.Text = $"Apply [{Settings.QuickHint}]");
        GameUi.BackHint(Add("Back",_back!,parent:row),Settings,"Back");
        return restore;
    }

    private void LinkMenu() => GameUi.FocusLine(true,true,_actions.Select(a => a.Button).ToArray());

    private static HSlider Volume(GridContainer grid, string name, int volume, int height = 32)
    {
        var line = new HBoxContainer { CustomMinimumSize = new(245,height) };
        var label = new Label { Text = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var amount = GameUi.Heading($"{volume}%",14);
        line.AddChild(label);
        line.AddChild(amount);
        var slider = new HSlider { Value = volume, Step = 1, AccessibilityName = name,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new(0,height) };
        grid.AddChild(line);
        grid.AddChild(slider);
        slider.ValueChanged += value => amount.Text = $"{value}%";
        // A zero-volume slider has no filled track to highlight.
        line.Draw += () =>
        {
            if (!slider.HasFocus()) return;
            float width = slider.Position.X + slider.Size.X - line.Position.X;
            line.DrawStyleBox(line.GetThemeStylebox("focus","OptionButton"),new Rect2(-12,0,width+20,line.Size.Y));
        };
        void Highlight()
        {
            line.QueueRedraw();
            var color = slider.HasFocus() ? GameUi.Amber : GameUi.Cyan;
            label.AddThemeColorOverride("font_color",slider.HasFocus() ? color : GameUi.Paper);
            amount.AddThemeColorOverride("font_color",color);
        }
        slider.FocusEntered += Highlight;
        slider.FocusExited += Highlight;
        Highlight();
        return slider;
    }

    private void Home()
    {
        if (_pause)
        {
            bool riding = _state.ActiveMission != null;
            bool mine = _state.ActiveMission?.Prologue == true;
            string info = mine ? "Rill   ·   Find your family in the loading yard" :
                GetParent() is World w ? $"{w.Objective()}   ·   {w.GetTotalCollectedMinerals()} minerals   ·   {w.ScrapCollected} scrap" :
                Campaign.Title(_state.Data);
            Page("Paused", $"Slot {_state.Slot}   /   {info}", Resume);
            if (GetParent() is World && _state.Sounds.RadioEnabled) ShowRadio();
            Add("Resume", Resume, true);
            Add("Settings", () => Options());
            if (GetParent() is World world)
                Add("Photo mode",() => OpenPhoto(world)).Name = "Photo";
            var warning = riding && !mine ? MenuWarning.FailMission : MenuWarning.None;
            if (mine) Add("Skip tutorial", () => Leave("Skip tutorial",ShipScene));
            else if (riding) Add("Return to ship", () => Leave("Return to ship",ShipScene),warning:warning);
            else Add("Save game", () => _message.Text = _state.SaveCampaign() ? $"Saved to slot {_state.Slot}." : _state.SaveError);
            Add(riding ? "Return to title" : "Save and return to title", () => Leave("Return to title",TitleScene),warning:warning);
            Add(riding ? "Exit game" : "Save and exit", () => Leave("Exit game",null),warning:warning);
            LinkMenu();
            return;
        }
        var (latest,preview) = Enumerable.Range(1,3).Select(i => (i,save: _state.Preview(i))).MaxBy(pair => pair.save.Time);
        bool saved = preview.Time > 0;
        Page("Main menu", saved ? $"Slot {latest}   /   {preview.Summary}" : "Wake up in the mines of Rill. Find your family.", null);
        if (saved) Add("Continue", () => Start(latest,false,preview.Time), true);
        Add("New game", () => Slots(true), !saved);
        Add("Load game", () => Slots(false));
        Add("Settings", () => Options());
        Add("Exit game", () => GetTree().Quit());
        LinkMenu();
    }

    private void Slots(bool create, Action? returnHome = null)
    {
        Page(create ? "New game" : "Load game", create ? "Choose a slot. Progress saves automatically." : "Choose a campaign to resume.",returnHome ?? BackTo(Home));
        Button? first = null;
        for (int i = 1; i <= 3; i++)
        {
            int slot = i;
            var preview = _state.Preview(slot);
            if (!create && preview.Time<0 && _state.Backup(slot) is { Time:>0 } backup)
            {
                var recover = Add($"Restore slot {slot}",() =>
                {
                    var back = _back;
                    Page($"Restore slot {slot}?","Load the previous save? The damaged file will be kept.\n"+backup.Summary,
                        BackTo(()=>Slots(false,back)));
                    Add("Cancel",_back!,true);
                    Add("Restore and load",() =>
                    {
                        if (_state.RestoreBackup(slot,backup.Time)) OpeningSequence.EnterCampaign(this,_state);
                        else _message.Text = "Could not restore. Check the slot and free disk space.";
                    },warning:MenuWarning.Confirm);
                    LinkMenu();
                },detail:"Unreadable · backup available",warning:MenuWarning.Confirm);
                first ??= recover;
                continue;
            }
            var button = Add($"Slot {slot}", () =>
            {
                if (!create || preview.Time == 0) { Start(slot,create,preview.Time); return; }
                var back = _back;
                Page($"Replace slot {slot}?", "This starts a new campaign. A backup of this save will be kept in the game data folder.",
                    BackTo(() => Slots(true,back)));
                Add("Cancel", _back!, true);
                Add("Replace and start", () => Start(slot,true,preview.Time),warning:MenuWarning.Confirm);
                LinkMenu();
            },detail:preview.Summary,warning:create && preview.Time > 0 ? MenuWarning.Replace : MenuWarning.None);
            GameUi.SetEnabled(button,preview.Time >= 0 && (create || preview.Time > 0));
            if (!button.Disabled && (!create || preview.Time == 0)) first ??= button;
        }
        var back = Add("Back", _back!);
        LinkMenu();
        (first ?? back).GrabFocus();
    }

    private void Start(int slot, bool create, long expectedTime)
    {
        if (_state.OpenSlot(slot,create,expectedTime))
        {
            if (create) OpeningSequence.Play(this,Portrait);
            else OpeningSequence.EnterCampaign(this,_state);
        }
        else _message.Text = _state.SaveError.Length > 0 ? _state.SaveError : "Could not open or back up this slot. Choose another.";
    }

    private void Leave(string action, string? scene)
    {
        if (_state.ActiveMission?.Prologue == true)
        {
            bool skip = scene == ShipScene;
            Page(action + "?", skip ? "Beam up now and start the search from your ship?" :
                "Continue will restart the ride at Shaft Nine.",BackTo(Home));
            Add("Cancel",_back!,true);
            Add(action,() =>
            {
                if (skip && !_state.FinishPrologue()) { _message.Text = _state.SaveError; return; }
                if (!skip) _state.EndPractice();
                GetTree().Paused = false;
                if (scene == null) GetTree().Quit();
                else GetTree().ChangeSceneToFile(scene);
            });
            LinkMenu();
            return;
        }
        bool abandon = _state.ActiveMission != null;
        Page(action + "?", abandon ? "Leaving counts as a failed mission. Unextracted cargo will be lost. Your campaign will be saved." :
            $"Save your progress to slot {_state.Slot} before leaving?",BackTo(Home));
        Add("Cancel", _back!, true);
        Add(abandon ? $"Abandon mission and {action.ToLowerInvariant()}" : "Save and continue", () =>
        {
            if (!_state.SaveCampaign(abandon)) { _message.Text = _state.SaveError; return; }
            GetTree().Paused = false;
            if (scene == null) GetTree().Quit();
            else GetTree().ChangeSceneToFile(scene);
        },warning:abandon ? MenuWarning.Confirm : MenuWarning.None);
        LinkMenu();
    }

    private void Resume()
    {
        GetTree().Paused = false;
        QueueFree();
    }

    private void ShowRadio()
    {
        var audio = _state.Sounds;
        var button = _nextTrack = new Button
        {
            Name = "NextTrack", Flat = true, FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            Position = _display.RadioOrigin, Size = new(332,65)
        };
        _shade.AddChild(button);
        void Refresh()
        {
            button.AccessibilityName = $"Grind Radio: {audio.RadioTitle}. Next track [{Settings.QuickHint}]";
            button.QueueRedraw();
        }
        button.Pressed += () =>
        {
            audio.Play(GameAudio.Cue.Click);
            audio.NextRecord();
            Refresh();
        };
        GameUi.FollowInput(button,Settings,Refresh);
        button.Draw += () =>
        {
            var accent = button.IsHovered() ? GameUi.Amber : GameUi.Cyan;
            GameUi.Faceplate(button,new(0,0,332,65),12,GameUi.Ink,accent);
            ReadOnlySpan<int> bars = [6,11,15,8,12];
            for (int i=0;i<bars.Length;i++)
                GameUi.Slab(button,new(25+i*4,29-bars[i],3,bars[i]),accent,1);
            button.DrawString(GameUi.Display,new(51,29),Settings.Mix[0] == 0 ? "GRIND RADIO  /  MUTED" : "GRIND RADIO",
                fontSize:14,modulate:accent);
            button.DrawString(GameUi.Italic,new(22,52),audio.RadioTitle,HorizontalAlignment.Left,208,18,GameUi.Paper);
            GameUi.Prompt(button,new(221,24),Settings.QuickHint,"Next track",GameUi.Paper,true);
        };
    }

    private void Options(Action? returnHome = null)
    {
        Page("Settings","Apply saves all tabs for every campaign.",returnHome ?? BackTo(Home));
        Add("Keyboard",() => EditSettings(0),Settings.Pad < 0);
        Add("Controller",() => EditSettings(1),Settings.Pad >= 0);
        Add("Display and volume",() => EditSettings(2));
        Add("Sound and accessibility",() => EditSettings(3));
        Add("Back",_back!);
        LinkMenu();
    }

    private void EditSettings(int section)
    {
        var home = _back;
        Page("Settings","",() =>
        {
            Options(home);
            _actions[section].Button.GrabFocus();
        },simple:false);
        _heading.Hide();
        var tabs = new HBoxContainer { Name = "SettingsTabs" };
        tabs.AddThemeConstantOverride("separation",4);
        _page.AddChild(tabs);
        _page.MoveChild(tabs,0);
        void Shoulder(bool previous)
        {
            var hint = new Control { CustomMinimumSize = new(34,0), MouseFilter = Control.MouseFilterEnum.Ignore };
            tabs.AddChild(hint);
            GameUi.FollowInput(hint,Settings,hint.QueueRedraw);
            hint.Draw += () => GameUi.Prompt(hint,new(0,7),Settings.Pad < 0 ? (previous ? "Q" : "E") :
                Settings.ButtonName(previous ? JoyButton.LeftShoulder : JoyButton.RightShoulder),"",GameUi.Paper,false);
        }
        // Keep drafts alive across shoulder presses. Apply saves all changed sections together.
        GridContainer Grid()
        {
            var grid = new GridContainer { Columns = 2, Visible = false };
            _page.AddChild(grid);
            return grid;
        }
        var bindings = Grid();
        var display = Grid();
        var sound = Grid();
        Bindings(bindings);
        var style = SettingChoice(bindings,"Manual / wall ride mode",["Toggle","Hold"],Settings.ToggleStyle ? 0 : 1);
        style.Name = "RideStyleMode";
        void StyleHelp() => _message.Text = style.Selected == 0
            ? "Press once to start. Press again to stop. Stays on through jumps."
            : "Keep the button down to manual or ride a wall. Release to stop.";
        style.FocusEntered += StyleHelp;
        style.ItemSelected += _ => StyleHelp();
        Func<bool>? applyDisplay = null, applySound = null;
        Action? resetDisplay = null;
        var restore = SettingsActions(() =>
        {
            bool ok = true;
            if (bindings.Visible || Settings.ToggleStyle != (style.Selected == 0) ||
                !_draft.SequenceEqual(Settings.Keys) || !_padDraft.SequenceEqual(Settings.Buttons))
            {
                Settings.ToggleStyle = style.Selected == 0;
                ok = Settings.Bind((Key[])_draft.Clone(),(JoyButton[])_padDraft.Clone());
            }
            if (applyDisplay != null) ok &= applyDisplay();
            if (applySound != null) ok &= applySound();
            _message.Text = ok ? "Settings saved." : "Applied for this session only. Could not write settings.";
        },() =>
        {
            if (section == 2) resetDisplay!();
            else
            {
                if (_padPage) _padDraft = GameSettings.PadDefaults();
                else _draft = GameSettings.Defaults();
                style.Select(0);
                RefreshKeys();
            }
            _message.Text = "Apply to save defaults.";
        });
        Shoulder(true);
        string[] names = ["Keyboard","Controller","Display","Sound & access"];
        var buttons = new Button[names.Length];
        for (int i=0;i<names.Length;i++)
        {
            int index = i;
            var tab = buttons[i] = Add(names[i],() => Show(index),parent:tabs);
            tab.ToggleMode = true;
            GameUi.Tab(tab);
        }
        Shoulder(false);
        GameUi.FocusLine(false,true,buttons);
        void Show(int index)
        {
            section = index;
            for (int i=0;i<buttons.Length;i++) buttons[i].SetPressedNoSignal(i == section);
            bindings.Visible = section < 2;
            display.Visible = section == 2;
            sound.Visible = section == 3;
            restore.Visible = !sound.Visible;
            GameUi.FocusLine(false,true,restore.GetParent().GetChildren().OfType<Button>().ToArray());
            if (bindings.Visible)
            {
                _padPage = section == 1;
                RefreshKeys();
                _message.Text = _padPage ? "Jump can share a button with one air trick. Start cancels." :
                    "Select an action and press a key. Shared keys swap. Esc cancels.";
                bindings.GetChild<Button>(0).GrabFocus();
            }
            else if (display.Visible)
            {
                applyDisplay ??= Display(display,out resetDisplay);
                _message.Text = "Left / right changes a value. Lower 3D scale for better performance.";
                display.GetChild<OptionButton>(1).GrabFocus();
            }
            else
            {
                applySound ??= Comfort(sound);
                sound.GetChild<OptionButton>(1).GrabFocus();
            }
        }
        _switchTab = step => Show((section+step+buttons.Length)%buttons.Length);
        Show(section);
    }

    private Func<bool> Display(GridContainer grid, out Action reset)
    {
        grid.AddThemeConstantOverride("v_separation",8);
        grid.AddThemeConstantOverride("h_separation",18);
        OptionButton Choice(string title, string[] items, int selected) => SettingChoice(grid,title,items,selected);
        var mode = Choice("Display mode",new[] {"Windowed","Fullscreen","Exclusive fullscreen"},Settings.Mode);
        var size = Choice("Window size",GameSettings.Sizes.Select(s => $"{s.X} × {s.Y}").ToArray(),Settings.Resolution);
        GameUi.SetEnabled(size,mode.Selected == 0);
        mode.ItemSelected += i => GameUi.SetEnabled(size,i == 0);
        var sync = Choice("Vertical sync",new[] {"Off","On"},Settings.Vsync ? 1 : 0);
        var fps = Choice("Frame limit",GameSettings.Limits.Select(n => n == 0 ? "Unlimited" : $"{n} FPS").ToArray(),Settings.Limit);
        var aa = Choice("3D anti-aliasing",new[] {"Off","2× MSAA","4× MSAA","8× MSAA"},Settings.Samples);
        var scale = Choice("3D render scale",GameSettings.Scales.Select(n => $"{n}%").ToArray(),Settings.RenderScale);
        var slider = Volume(grid,"Master volume",Settings.Volume);
        reset = () =>
        {
            mode.Select(1);
            size.Select(1);
            GameUi.SetEnabled(size,false);
            sync.Select(1);
            fps.Select(0);
            aa.Select(2);
            scale.Select(4);
            slider.Value = 100;
        };
        return () =>
        {
            // Visiting Display should not resize the window when applying an unrelated change.
            if (!grid.Visible && Settings.Mode == mode.Selected && Settings.Resolution == size.Selected &&
                Settings.Vsync == (sync.Selected == 1) && Settings.Limit == fps.Selected && Settings.Samples == aa.Selected &&
                Settings.RenderScale == scale.Selected && Settings.Volume == (int)slider.Value) return true;
            Settings.Mode = mode.Selected;
            Settings.Resolution = size.Selected;
            Settings.Vsync = sync.Selected == 1;
            Settings.Limit = fps.Selected;
            Settings.Samples = aa.Selected;
            Settings.RenderScale = scale.Selected;
            Settings.Volume = (int)slider.Value;
            return Settings.SaveDisplay();
        };
    }

    private static OptionButton SettingChoice(GridContainer grid, string title, string[] items, int selected)
    {
        var label = new Label { Text = title };
        grid.AddChild(label);
        var option = new OptionButton { AccessibilityName = title, CustomMinimumSize = new(0,34), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        GameUi.InlineChoice(option);
        grid.AddChild(option);
        option.FocusEntered += () => label.AddThemeColorOverride("font_color",GameUi.Amber);
        option.FocusExited += () => label.RemoveThemeColorOverride("font_color");
        foreach (string item in items) option.AddItem(item);
        option.Select(selected);
        return option;
    }

    private Func<bool> Comfort(GridContainer grid)
    {
        grid.AddThemeConstantOverride("h_separation",18);
        grid.AddThemeConstantOverride("v_separation",_state.Sounds.HasRadio ? 2 : 3);
        var preset = SettingChoice(grid,"Listening preset",
            ["Balanced","Immersive","Headphones","Night mode","Combat focus"],(int)Settings.Preset);
        string Detail() => (ListeningPreset)preset.Selected switch
        {
            ListeningPreset.Immersive => "Bring the surroundings and echoes closer.",
            ListeningPreset.Headphones => "Widen left and right cues and soften echoes.",
            ListeningPreset.Night => "Soften loud peaks and bring up quiet detail.",
            ListeningPreset.Combat => "Pull back music and scenery to hear threats.",
            _ => "Keep movement, music and warnings balanced."
        };
        void Describe() => _message.Text = Detail() + " Apply to save.";
        preset.ItemSelected += _ => Describe();
        preset.FocusEntered += Describe;
        OptionButton? music = null;
        if (_state.Sounds.HasRadio)
        {
            music = SettingChoice(grid,"Mission music",["Grind Radio","Adaptive score"],Settings.GrindRadio ? 0 : 1);
            void MusicHint() => _message.Text = music.Selected == 0
                ? $"Shuffle songs during rides. Pause and press {Settings.QuickHint} to skip."
                : "Music follows your speed, tricks and combat. Apply to save.";
            music.FocusEntered += MusicHint;
            music.ItemSelected += _ => MusicHint();
        }
        var mix = (int[])Settings.Mix.Clone();
        for (int i=0;i<mix.Length;i++)
        {
            int index = i;
            string name = GameSettings.Buses[i] switch
            {
                GameSettings.BoardBus => "Motor & grind",
                GameSettings.ReflectionsBus => "Reverb & echo",
                var bus => bus
            };
            var slider = Volume(grid,name,mix[i],music == null ? 26 : 22);
            slider.ValueChanged += n => mix[index]=(int)n;
        }
        CheckBox Toggle(string name, bool value)
        {
            var box = new CheckBox { Text = name, ButtonPressed = value, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            grid.AddChild(box);
            return box;
        }
        var numbers = Toggle("Damage numbers",Settings.Numbers);
        var flash = Toggle("Reduce impact flashes",Settings.ReducedFlash);
        var motion = Toggle("Steady camera and reduce motion",Settings.ReducedMotion);
        var rumble = Toggle("Controller vibration",Settings.Vibration);
        var hints = Toggle("Ride lessons",Settings.Hints);
        var contrast = Toggle("Highlight rails and strike edges",Settings.Contrast);
        var chirps = Toggle("Dialogue chirps",Settings.Chirps);
        string[] speakers = ["Ren", "Iva", "crew"];
        int speaker = 0;
        var preview = new Button { Text = "Hear Ren" };
        grid.AddChild(preview);
        GameUi.SetEnabled(preview,Settings.Chirps);
        chirps.Toggled += on => GameUi.SetEnabled(preview,on);
        preview.Pressed += () =>
        {
            _state.Sounds.Preview(preview, speaker);
            speaker = (speaker+1) % speakers.Length;
            preview.Text = $"Hear {speakers[speaker]}";
        };
        return () =>
        {
            Settings.Preset = (ListeningPreset)preset.Selected;
            if (music != null) Settings.GrindRadio = music.Selected == 0;
            Settings.Chirps = chirps.ButtonPressed;
            Settings.Numbers = numbers.ButtonPressed;
            Settings.ReducedFlash = flash.ButtonPressed;
            Settings.ReducedMotion = motion.ButtonPressed;
            Settings.Vibration = rumble.ButtonPressed;
            Settings.Hints = hints.ButtonPressed;
            Settings.Contrast = contrast.ButtonPressed;
            mix.CopyTo(Settings.Mix,0);
            return Settings.SaveComfort();
        };
    }

    private void Bindings(GridContainer grid)
    {
        _draft = (Key[])Settings.Keys.Clone();
        _padDraft = (JoyButton[])Settings.Buttons.Clone();
        grid.AddThemeConstantOverride("h_separation",16);
        grid.AddThemeConstantOverride("v_separation",6);
        for (int i = 0; i < _draft.Length; i++)
        {
            int index = i;
            var button = Add(GameSettings.Controls[i].Label, () =>
            {
                _capture = index;
                RefreshKeys();
                _message.Text = $"Press a {(_padPage ? "button" : "key")} for {GameSettings.Controls[index].Label}. {(_padPage ? "Start" : "Esc")} cancels.";
            },parent:grid);
            button.Alignment = HorizontalAlignment.Left;
            var key = _bindings[i] = GameUi.Heading("",14);
            key.Name = "Binding";
            key.HorizontalAlignment = HorizontalAlignment.Center;
            key.MouseFilter = Control.MouseFilterEnum.Ignore;
            key.AddThemeStyleboxOverride("normal",GameUi.Box("0a1121","405273"));
            button.AddChild(key);
            key.SetAnchorsPreset(Control.LayoutPreset.RightWide);
            key.OffsetLeft = -87;
            key.OffsetRight = -10;
            key.OffsetTop = 5;
            key.OffsetBottom = -5;
        }
    }

    private void RefreshKeys()
    {
        for (int i = 0; i < _draft.Length; i++)
        {
            var key = _bindings[i];
            key.Text = i == _capture ? "…" : _padPage ? Settings.ButtonName(_padDraft[i]) : GameSettings.KeyName(_draft[i]);
            key.AddThemeColorOverride("font_color",i == _capture ? GameUi.Amber : GameUi.Cyan);
            key.GetParent<Button>().AccessibilityDescription = i == _capture ? "Waiting for input" : $"Assigned to {key.Text}";
        }
    }

    public override void _Input(InputEvent e)
    {
        if (_photo!=null)
        {
            if (_capturing || e.IsActionPressed("ui_cancel"))
            {
                GetViewport().SetInputAsHandled();
                if (!_capturing) ClosePhoto();
            }
            return;
        }
        if (_capture < 0)
        {
            int step = GameSettings.TabStep(e);
            if (_switchTab != null && step != 0)
            {
                GetViewport().SetInputAsHandled();
                _switchTab(step);
            }
            else if ((_apply ?? _nextTrack) is Button quick && GameSettings.QuickAction(e))
            {
                GetViewport().SetInputAsHandled();
                quick.EmitSignal(Button.SignalName.Pressed);
            }
            else if (_back != null && e.IsActionPressed("ui_cancel"))
            {
                GetViewport().SetInputAsHandled();
                _backPressed = true;
            }
            return;
        }
        GetViewport().SetInputAsHandled();
        if (e is InputEventMouseButton { Pressed: true } || e.IsActionPressed(_padPage ? "ride_pause" : "ui_cancel"))
        {
            _capture = -1;
            RefreshKeys();
            _message.Text = "Binding cancelled.";
            return;
        }
        if (_padPage)
        {
            if (e is not InputEventJoypadButton { Pressed:true } button) return;
            if (!GameSettings.Allowed(button.ButtonIndex)) { _message.Text = "Reserved button. Choose a listed button."; return; }
            GameSettings.AssignButton(_padDraft,_capture,button.ButtonIndex);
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
        // Only act on Cancel delivered to this page. A dropdown handles its own Cancel.
        if (!_backPressed) return;
        _backPressed = false;
        _back?.Invoke();
    }
}
