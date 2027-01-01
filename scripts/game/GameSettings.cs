#nullable enable
using Godot;
using System;
using System.Linq;

internal enum ListeningPreset { Balanced, Immersive, Headphones, Night, Combat }

public sealed class GameSettings
{
    private const int Jump = 2, FirstTrick = 4;
    public static readonly (string Action, string Label, Key Default, JoyButton Button)[] Controls =
    {
        ("ride_left", "Ride / balance left", Key.Left, JoyButton.DpadLeft),
        ("ride_right", "Ride / balance right", Key.Right, JoyButton.DpadRight),
        ("ride_jump", "Charge / release jump", Key.Space, JoyButton.A),
        ("grind", "Hold to grind", Key.Shift, JoyButton.Y),
        ("trick_flip", "Trick 1", Key.Key1, JoyButton.A),
        ("trick_grab", "Trick 2", Key.Key2, JoyButton.B),
        ("trick_alt_flip", "Trick 3", Key.Key3, JoyButton.X),
        ("ultimate", "Ultimate", Key.Key4, JoyButton.LeftShoulder),
        ("interact", "Use station / gate", Key.E, JoyButton.DpadDown),
        ("inventory", "Inventory", Key.I, JoyButton.Back),
        ("stats", "Character stats", Key.C, JoyButton.RightStick),
        ("ride_style", "Manual / wall ride", Key.Ctrl, JoyButton.RightShoulder)
    };
    public static readonly Vector2I[] Sizes = { new(960,540), new(1280,720), new(1600,900), new(1920,1080), new(2560,1440) };
    public static readonly int[] Limits = { 0, 30, 60, 90, 120, 144, 240 };
    private static string Path => GameState.Smoke ? "user://smoke-settings.cfg" : "user://settings.cfg";
    private readonly ConfigFile _file = new();
    private Window _window = null!;
    public Key[] Keys { get; private set; } = Defaults();
    public static Key[] Defaults() => Controls.Select(c => c.Default).ToArray();
    public static string KeyName(Key key) => key switch
    {
        Key.Backspace => "Bksp", Key.Pageup => "PgUp", Key.Pagedown => "PgDn",
        Key.Capslock => "Caps", Key.Scrolllock => "ScrLk", Key.Numlock => "NumLk",
        Key.Print => "PrtSc", _ => OS.GetKeycodeString(key)
    };
    public static JoyButton[] PadDefaults() => Controls.Select(c => c.Button).ToArray();
    public static bool Allowed(JoyButton button) => button is JoyButton.DpadUp or JoyButton.LeftStick or JoyButton.RightShoulder ||
        Controls.Any(c => c.Button == button);
    private static bool IsTrick(int index) => index is >= FirstTrick and < FirstTrick + PlayerLoadout.TrickCount;
    private static bool CanAssign(JoyButton[] buttons, int index, JoyButton button)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            if (i == index || buttons[i] != button) continue;
            if (i == Jump && IsTrick(index) || index == Jump && IsTrick(i)) continue;
            return false;
        }
        return true;
    }

    public static void AssignButton(JoyButton[] buttons, int index, JoyButton button)
    {
        if (CanAssign(buttons,index,button)) { buttons[index] = button; return; }
        // Swap occupied buttons together so a shared jump/trick pair remains valid.
        var previous = buttons[index];
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] == previous) buttons[i] = button;
            else if (buttons[i] == button) buttons[i] = previous;
    }

    internal static string? SharedJumpTrick { get; private set; }
    public JoyButton[] Buttons { get; private set; } = PadDefaults();
    public int Pad { get; private set; } = -1;
    public string PauseHint => Pad < 0 ? "Esc" : "Start";
    public string BackHint => Pad < 0 ? "Esc" : ButtonName(JoyButton.B);
    public string AcceptHint => Pad < 0 ? "Enter" : ButtonName(JoyButton.A);
    public string TabHint => Pad < 0 ? "Q / E" : $"{ButtonName(JoyButton.LeftShoulder)} / {ButtonName(JoyButton.RightShoulder)}";
    public string PageHint
    {
        get
        {
            var prev = MenuKey(Key.Q,JoyButton.LeftShoulder);
            var next = MenuKey(Key.E,JoyButton.RightShoulder);
            return prev == "" ? next : next == "" ? prev : $"{prev} / {next}";
        }
    }
    public string QuickHint => Pad < 0 ? "F" : ButtonName(JoyButton.X);
    public string InteractHint => NameOf(8);
    public string InventoryHint => NameOf(9);
    public string StatsHint => NameOf(10);
    internal string StyleHint => NameOf(11);
    internal bool ToggleStyle { get; set; } = true;
    internal string StylePrompt => $"{(ToggleStyle ? "Tap" : "Hold")} [{StyleHint}]";
    internal string EquipKickflipHint => $"Open Inventory [{InventoryHint}]. Select Kickflip, then a trick slot to use Ice Lance.";
    internal event Action? PromptsChanged;
    private bool _sony;
    public string ButtonName(JoyButton b) => b switch
    {
        JoyButton.A => _sony ? "×" : "A", JoyButton.B => _sony ? "○" : "B",
        JoyButton.X => _sony ? "□" : "X", JoyButton.Y => _sony ? "△" : "Y",
        JoyButton.LeftShoulder => _sony ? "L1" : "LB", JoyButton.RightShoulder => _sony ? "R1" : "RB",
        JoyButton.LeftStick => "L3", JoyButton.RightStick => "R3", JoyButton.Back => _sony ? "Share" : "View",
        JoyButton.DpadLeft => "←", JoyButton.DpadRight => "→", JoyButton.DpadUp => "↑", JoyButton.DpadDown => "↓",
        _ => b.ToString()
    };
    public string NameOf(int index) => Pad < 0 ? KeyName(Keys[index]) : ButtonName(Buttons[index]);

    // Inventory and stats bindings take priority over the fixed menu shortcuts.
    public string MenuKey(Key key, JoyButton button)
    {
        if (Pad < 0) return key == Keys[9] || key == Keys[10] ? "" : KeyName(key);
        return button == Buttons[9] || button == Buttons[10] ? "" : ButtonName(button);
    }

    public static int PageStep(InputEvent input) =>
        input.IsActionPressed("inventory") || input.IsActionPressed("stats") ? 0 : TabStep(input);

    // A stick sends many motion events during one tilt. Match Godot's one-step focus movement.
    public static bool MenuPress(InputEvent input, StringName action) => input is InputEventJoypadMotion
        ? Input.IsActionJustPressedByEvent(action,input) : input.IsActionPressed(action,true);

    // Settings and standalone stations have no inventory or stats shortcuts.
    public static int TabStep(InputEvent input) => input switch
    {
        InputEventJoypadButton { Pressed:true, ButtonIndex:JoyButton.LeftShoulder } or
            InputEventKey { Pressed:true, Echo:false, Keycode:Key.Q } => -1,
        InputEventJoypadButton { Pressed:true, ButtonIndex:JoyButton.RightShoulder } or
            InputEventKey { Pressed:true, Echo:false, Keycode:Key.E } => 1,
        _ => 0
    };

    public static bool QuickAction(InputEvent input) => input is
        InputEventJoypadButton { Pressed:true, ButtonIndex:JoyButton.X } or
        InputEventKey { Pressed:true, Echo:false, Keycode:Key.F };

    public static bool ScrapAction(InputEvent input) => input is
        InputEventJoypadButton { Pressed:true, ButtonIndex:JoyButton.Y } or
        InputEventKey { Pressed:true, Echo:false, Keycode:Key.Delete };

    public void Device(InputEvent e)
    {
        int pad = e switch
        {
            InputEventJoypadButton { Pressed:true } or InputEventJoypadMotion { AxisValue: > .45f or < -.45f } => e.Device,
            InputEventKey { Pressed:true } or InputEventMouseButton { Pressed:true } => -1,
            // Ignore synthetic hover events and keep the ride controls on the pad outside menus.
            InputEventMouseMotion motion when Pad >= 0 && motion.Relative.LengthSquared() >= 4 &&
                _window.GuiGetFocusOwner() != null => -1,
            _ => Pad
        };
        UsingPad = pad >= 0;
        if (pad == Pad) return;
        if (Pad>=0 && _impactUntil>Time.GetTicksMsec()) Input.StopJoyVibration(Pad);
        _impactUntil = 0;
        Pad = pad;
        var name = pad < 0 ? "" : Input.GetJoyName(pad).ToLowerInvariant();
        _sony = name.Contains("sony") || name.Contains("playstation") || name.Contains("dual");
        UpdateEquipmentKeys();
        PromptsChanged?.Invoke();
    }
    private void UpdateEquipmentKeys()
    {
        for (int i = 0; i < EquipmentArt.Keys.Length; i++) EquipmentArt.Keys[i] = NameOf(i+2);
    }
    private ulong _impactUntil;
    internal enum Pulse { Grind, Ride, Strike, Landing, Hull }
    private Pulse _pulsePriority;
    internal void HullPulse(PlayerController.HullStrike hit)
    {
        // Fast motor for the glassy snap; low motor for transmitted force.
        if (hit.ShieldBroken) BoardPulse(.73f,.24f+.45f*hit.Through,.17f,Pulse.Hull);
        else if (hit.Through>0) BoardPulse(.21f+.07f*hit.Through,.62f*hit.Through,.15f,Pulse.Hull);
        else BoardPulse(.41f,.055f,.064f,Pulse.Strike);
    }

    internal void BoardPulse(float weak,float strong,float seconds,Pulse priority = Pulse.Ride)
    {
        if (!Vibration || Pad<0) return;
        ulong now = Time.GetTicksMsec();
        if (now<_impactUntil && priority<=_pulsePriority) return;
        _pulsePriority = priority;
        _impactUntil = now+(ulong)Mathf.CeilToInt(seconds*1000);
        Input.StartJoyVibration(Pad,weak,strong,seconds);
    }
    public static string LeftAction { get; private set; } = "ui_left";
    public static bool UsingPad { get; private set; }
    public static string RightAction { get; private set; } = "ui_right";
    private Key _thrustUp, _thrustDown;
    internal string ThrustHint => Pad >= 0 ? "Left stick" :
        $"{NameOf(0)}/{NameOf(1)} + {KeyName(_thrustUp)}/{KeyName(_thrustDown)}";
    public static readonly int[] Scales = { 50, 67, 75, 85, 100 };
    public int Mode, Resolution = 1, Limit, Samples = 2, Volume = 100, RenderScale = 4;
    public bool Vsync = true, Chirps = true;
    internal bool GrindRadio { get; set; } = true;
    public bool Numbers = true, ReducedFlash, ReducedMotion, Vibration = true, Hints = true, Contrast;
    public const string BoardBus = "Board", ReflectionsBus = "Reflections";
    public static readonly string[] Buses = { "Music","SFX","Ambience","UI",BoardBus,ReflectionsBus };
    public int[] Mix { get; } = { 65,100,60,90,75,70 };
    internal ListeningPreset Preset { get; set; }
    internal event Action? MixChanged;

    public void Initialize(Window window)
    {
        _window = window;
        Mode = window.Mode == Window.ModeEnum.Windowed ? 0 : 1;
        if (_file.Load(Path) == Error.Ok)
        {
            int Read(string key, int fallback, int max) => Math.Clamp(_file.GetValue("settings",key,fallback).AsInt32(),0,max);
            Mode = Read("mode",Mode,2);
            Resolution = Read("resolution",1,Sizes.Length-1);
            Limit = Read("limit",0,Limits.Length-1);
            Samples = Read("samples",2,3);
            RenderScale = Read("scale",4,Scales.Length-1);
            Volume = Read("volume",100,100);
            Vsync = Read("vsync",1,1) == 1;
            Numbers = Read("numbers",1,1) == 1;
            ReducedFlash = Read("flash",0,1) == 1;
            ReducedMotion = Read("motion",0,1) == 1;
            Vibration = Read("vibration",1,1) == 1;
            Contrast = Read("contrast",0,1) == 1;
            Hints = Read("hints",1,1) == 1;
            Chirps = Read("chirps",1,1) == 1;
            ToggleStyle = Read("toggle_style",1,1) == 1;
            GrindRadio = Read("grind_radio",1,1) == 1;
            int preset = _file.GetValue("settings","listening",0).AsInt32();
            Preset = Enum.IsDefined((ListeningPreset)preset) ? (ListeningPreset)preset : ListeningPreset.Balanced;
            for (int i=0;i<Mix.Length;i++) Mix[i] = Read(Buses[i],Mix[i],100);
            for (int i = 0; i < Keys.Length; i++)
            {
                Buttons[i] = (JoyButton)_file.GetValue("pad",Controls[i].Action,(int)Buttons[i]).AsInt32();
                Keys[i] = (Key)_file.GetValue("keys",Controls[i].Action,(long)Keys[i]).AsInt64();
            }
            MigrateControls();
            if (Buttons.Where((b,i) => !Allowed(b) || !CanAssign(Buttons,i,b)).Any()) Buttons = PadDefaults();
            if (Keys.Distinct().Count() != Keys.Length || Keys.Any(k => !Allowed(k))) Keys = Defaults();
            ApplyDisplay();
        }
        ApplyMix();
        Bind();
        var confirm = new InputEventJoypadButton { ButtonIndex = JoyButton.A };
        if (!InputMap.ActionHasEvent("ui_accept",confirm)) InputMap.ActionAddEvent("ui_accept",confirm);
        var cancel = new InputEventJoypadButton { ButtonIndex = JoyButton.B };
        if (!InputMap.ActionHasEvent("ui_cancel",cancel)) InputMap.ActionAddEvent("ui_cancel",cancel);
        var start = new InputEventJoypadButton { ButtonIndex = JoyButton.Start };
        InputMap.ActionAddEvent("ui_cancel",start);
        // B can back out of menus, but is a riding control while the simulation is running.
        InputMap.AddAction("ride_pause");
        InputMap.ActionAddEvent("ride_pause",new InputEventKey { Keycode = Key.Escape });
        InputMap.ActionAddEvent("ride_pause",start);
        foreach (var (action,axis) in new[] { ("menu_side",JoyAxis.TriggerLeft), ("menu_inspect",JoyAxis.TriggerRight) })
        {
            InputMap.AddAction(action);
            InputMap.ActionAddEvent(action,new InputEventJoypadMotion { Axis = axis, AxisValue = 1 });
        }
    }

    public string SideHint => Pad < 0 ? "Tab" : _sony ? "L2" : "LT";
    public string InspectHint => Pad < 0 ? MenuKey(Key.R,JoyButton.Invalid) : _sony ? "R2" : "RT";
    public static bool SwitchSide(InputEvent input) => input is InputEventKey { Pressed:true, Echo:false, Keycode:Key.Tab }
        || input is InputEventJoypadMotion && Input.IsActionJustPressedByEvent("menu_side",input);
    public static bool InspectItem(InputEvent input) => input is InputEventKey { Pressed:true, Echo:false, Keycode:Key.R }
        || input is InputEventJoypadMotion && Input.IsActionJustPressedByEvent("menu_inspect",input);

    private void MigrateControls()
    {
        const string retired = "trick_slot_4";
        // Old settings stored every default. Preserve custom assignments.
        if (_file.HasSectionKey("keys",retired))
        {
            int ultimate = Array.FindIndex(Controls,c => c.Action == "ultimate");
            if (Keys[ultimate] == Key.Q && !Keys.Contains(Key.Key4)) Keys[ultimate] = Key.Key4;
            _file.EraseSectionKey("keys",retired);
        }
        if (_file.HasSectionKey("pad",retired))
        {
            void Move(string action, JoyButton old)
            {
                int i = Array.FindIndex(Controls,c => c.Action == action);
                if (Buttons[i] == old && CanAssign(Buttons,i,Controls[i].Button)) Buttons[i] = Controls[i].Button;
            }
            Move("trick_flip",JoyButton.X);
            Move("trick_alt_flip",JoyButton.RightShoulder);
            Move("trick_grab",JoyButton.Y);
            Move("grind",JoyButton.LeftShoulder);
            Move("ultimate",JoyButton.LeftStick);
            _file.EraseSectionKey("pad",retired);
        }
        // A rider may already have put another action on Ctrl or RB. Pick a
        // free binding for the new action before checking for duplicates.
        int style = Array.FindIndex(Controls,c => c.Action == "ride_style");
        if (!_file.HasSectionKey("keys","ride_style") && Keys.Take(style).Contains(Keys[style]))
            Keys[style] = Enumerable.Range((int)Key.A,26).Select(k => (Key)k).First(k => !Keys.Contains(k));
        if (!_file.HasSectionKey("pad","ride_style") && !CanAssign(Buttons,style,Buttons[style]))
            Buttons[style] = Enum.GetValues<JoyButton>().First(b => Allowed(b) && CanAssign(Buttons,style,b));
    }

    public static bool Allowed(Key key) => key is not (Key.None or Key.Unknown or Key.Escape or Key.Tab or Key.Enter or Key.KpEnter)
        && KeyName(key).Length is > 0 and <= 7;

    public bool Bind(Key[]? keys = null, JoyButton[]? pad = null)
    {
        if (keys != null) Keys = keys;
        if (pad != null) Buttons = pad;
        LeftAction = Keys[0] == Key.Left ? "ui_left" : "ride_left";
        RightAction = Keys[1] == Key.Right ? "ui_right" : "ride_right";
        // Track the shared pad button separately so Space + 1 can still queue a keyboard trick.
        SharedJumpTrick = null;
        if (!InputMap.HasAction("shared_jump")) InputMap.AddAction("shared_jump");
        InputMap.ActionEraseEvents("shared_jump");
        for (int i = 0; i < Keys.Length; i++)
        {
            string action = Controls[i].Action;
            if (!InputMap.HasAction(action)) InputMap.AddAction(action);
            InputMap.ActionEraseEvents(action);
            InputMap.ActionAddEvent(action,new InputEventKey { Keycode = Keys[i] });
            var button = new InputEventJoypadButton { ButtonIndex = Buttons[i] };
            InputMap.ActionAddEvent(action,button);
            if (IsTrick(i) && Buttons[i] == Buttons[Jump])
            {
                SharedJumpTrick = action;
                InputMap.ActionAddEvent("shared_jump",button);
            }
            if (i < 2) InputMap.ActionAddEvent(action,new InputEventJoypadMotion { Axis = JoyAxis.LeftX, AxisValue = i == 0 ? -1 : 1 });
            _file.SetValue("pad",action,(int)Buttons[i]);
            _file.SetValue("keys",action,(long)Keys[i]);
        }
        // Vertical thrust is confined to the outage. Respect existing custom
        // bindings (e.g. Up for jump) without changing anyone's saved controls.
        Key BindJet(string action,Key preferred,Key alternate,JoyButton button,float axis,Key reserved=Key.None)
        {
            var key = !Keys.Contains(preferred) ? preferred : !Keys.Contains(alternate) ? alternate :
                Enumerable.Range((int)Key.A,26).Select(k => (Key)k)
                    .First(k => !Keys.Contains(k) && k!=Key.W && k!=Key.S && k!=reserved);
            if (!InputMap.HasAction(action)) InputMap.AddAction(action);
            InputMap.ActionEraseEvents(action);
            InputMap.ActionAddEvent(action,new InputEventKey { Keycode = key });
            if (!Buttons.Contains(button) || Buttons[8] == button)
                InputMap.ActionAddEvent(action,new InputEventJoypadButton { ButtonIndex = button });
            InputMap.ActionAddEvent(action,new InputEventJoypadMotion { Axis = JoyAxis.LeftY, AxisValue = axis });
            return key;
        }
        _thrustUp = BindJet("thrust_up",Key.Up,Key.W,JoyButton.DpadUp,-1);
        _thrustDown = BindJet("thrust_down",Key.Down,Key.S,JoyButton.DpadDown,1,_thrustUp);
        UpdateEquipmentKeys();
        if (keys == null && pad == null) return true;
        _file.SetValue("settings","toggle_style",ToggleStyle ? 1 : 0);
        PromptsChanged?.Invoke();
        return _file.Save(Path) == Error.Ok;
    }

    internal void ApplyMix()
    {
        for (int i=0;i<Mix.Length;i++)
        {
            int bus = AudioServer.GetBusIndex(Buses[i]);
            if (bus < 0) continue;
            AudioServer.SetBusMute(bus,Mix[i] == 0);
            // Apply trims to the saved faders without accumulating them on each switch.
            float trim = (Preset,Buses[i]) switch
            {
                (ListeningPreset.Immersive,"Ambience") => 3,
                (ListeningPreset.Immersive,ReflectionsBus) => 2,
                (ListeningPreset.Headphones,ReflectionsBus) => -2,
                (ListeningPreset.Night,"Ambience") => 2,
                (ListeningPreset.Combat,"Ambience") => -5,
                (ListeningPreset.Combat,"Music" or BoardBus) => -3,
                (ListeningPreset.Combat,ReflectionsBus) => -6,
                _ => 0
            };
            AudioServer.SetBusVolumeDb(bus,Mathf.LinearToDb(Math.Max(1,Mix[i])/100f) + trim);
        }
        MixChanged?.Invoke();
    }

    public bool SaveComfort()
    {
        for (int i=0;i<Mix.Length;i++) _file.SetValue("settings",Buses[i],Mix[i]);
        _file.SetValue("settings","numbers",Numbers ? 1 : 0);
        _file.SetValue("settings","motion",ReducedMotion ? 1 : 0);
        _file.SetValue("settings","flash",ReducedFlash ? 1 : 0);
        _file.SetValue("settings","vibration",Vibration ? 1 : 0);
        _file.SetValue("settings","contrast",Contrast ? 1 : 0);
        _file.SetValue("settings","hints",Hints ? 1 : 0);
        _file.SetValue("settings","chirps",Chirps ? 1 : 0);
        _file.SetValue("settings","grind_radio",GrindRadio ? 1 : 0);
        _file.SetValue("settings","listening",(int)Preset);
        ApplyMix();
        return _file.Save(Path) == Error.Ok;
    }

    public bool SaveDisplay()
    {
        _file.SetValue("settings","mode",Mode);
        _file.SetValue("settings","resolution",Resolution);
        _file.SetValue("settings","limit",Limit);
        _file.SetValue("settings","samples",Samples);
        _file.SetValue("settings","scale",RenderScale);
        _file.SetValue("settings","volume",Volume);
        _file.SetValue("settings","vsync",Vsync ? 1 : 0);
        ApplyDisplay();
        return _file.Save(Path) == Error.Ok;
    }

    private void ApplyDisplay()
    {
        Engine.MaxFps = Limits[Limit];
        _window.Msaa3D = (Viewport.Msaa)Samples;
        _window.Scaling3DScale = Scales[RenderScale]/100f;
        AudioServer.SetBusMute(0,Volume == 0);
        AudioServer.SetBusVolumeDb(0,Mathf.LinearToDb(Math.Max(1,Volume)/100f));
        if (DisplayServer.GetName() == "headless") return;
        _window.Mode = Mode switch { 0 => Window.ModeEnum.Windowed, 1 => Window.ModeEnum.Fullscreen, _ => Window.ModeEnum.ExclusiveFullscreen };
        if (Mode == 0)
        {
            var area = DisplayServer.ScreenGetUsableRect(_window.CurrentScreen);
            var size = Sizes[Resolution];
            float scale = Math.Min(1f,Math.Min((area.Size.X-16f)/size.X,(area.Size.Y-48f)/size.Y));
            _window.Size = (Vector2I)((Vector2)size * scale);
            _window.Position = area.Position + (area.Size - _window.Size)/2;
        }
        DisplayServer.WindowSetVsyncMode(Vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
    }
}
