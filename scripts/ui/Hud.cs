using Godot;
using System.Linq;

public partial class Hud : CanvasLayer
{
    private ModuleBar _bar = null!;
    private Label _notice = null!;
    private float _remaining;
    private bool _gateAnnounced;
    private readonly Label _cargo = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private int _lastSegment = -1;
    private int _lastRaw = -1, _lastScrap = -1;
    private readonly Label _effects = new() { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new(16,54) };
    private ulong _nextEffects;
    private Label _guide;
    private GameSettings _controls;
    private bool _landed;
    private readonly Label _objective = new() { HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = Control.MouseFilterEnum.Ignore };

    public override void _Ready()
    {
        _bar = GetNode<ModuleBar>("ModuleBar");
        _notice = GetNode<Label>("Notice");
        AddChild(_cargo);
        _cargo.Position = new(14,12);
        _cargo.AddThemeFontSizeOverride("font_size",12);
        _cargo.AddThemeStyleboxOverride("normal",GameUi.Box("091224e0","24374c",7));
        _cargo.Modulate = new("ffda96");
        AddChild(_objective);
        _objective.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _objective.OffsetLeft = -417;
        _objective.OffsetRight = -14;
        _objective.OffsetTop = 12;
        _objective.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _objective.AddThemeFontSizeOverride("font_size", 12);
        _objective.AddThemeStyleboxOverride("normal",GameUi.Box("091224e0","24374c",7));
        AddChild(_effects);
        _effects.Modulate = new("90f5e5");
        _effects.AddThemeFontSizeOverride("font_size",12);
        _effects.AddThemeConstantOverride("outline_size",3);
        _effects.AddThemeColorOverride("font_outline_color",new Color("091224"));
    }

    public void StartTutorial(GameSettings controls)
    {
        _controls = controls;
        _guide = new Label
        {
            Name = "RideGuide", HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(_guide);
        _guide.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _guide.OffsetLeft = -300;
        _guide.OffsetRight = 300;
        _guide.OffsetTop = -158;
        _guide.OffsetBottom = -128;
        _guide.AddThemeFontSizeOverride("font_size", 13);
        _guide.AddThemeColorOverride("font_color", new Color("a5f5ff"));
        _guide.AddThemeStyleboxOverride("normal", GameUi.Box("091224ee","36798c",6));
        GetParent<World>().Player.LandedTricks += _ => _landed = true;
    }

    private string Lesson(World world, PlayerController player)
    {
        string Key(int index) => $"[{_controls.NameOf(index)}]";
        int segment = world.SegmentIndex;
        if (world.IsMissionComplete() || player.IsDead) return "";
        if (player.IsRecovering) return "Finish your trick and level the board before landing.";
        if (world.Events.Locked) return $"Survive the lockdown. Jump and tap {Key(4)} to fire Ice Lance.";
        if (player.IsGrinding) return $"Balance with {Key(0)} / {Key(1)}. Charge and release {Key(2)} to jump off.";
        if (segment >= 10) return $"Ride {Key(1)} through the green gate to keep your cargo.";
        if (segment == 5 || segment == 4 && player.Position.X > 4.65f * MissionRoute.Width)
            return $"Gap ahead: release a charged {Key(2)} near the edge or hold {Key(3)} for the rail.";
        if (segment == 2 || segment == 1 && player.Position.X > 1.6f * MissionRoute.Width)
            return $"Jump toward the gold rail. Hold {Key(3)} as you descend to grind and gain a shield.";
        if (player.JumpCharge > 0)
            return player.JumpCharge >= .98f ? $"Release {Key(2)}, then tap {Key(4)} in the air." : $"Hold {Key(2)} to charge   {player.JumpCharge:0%}";
        if (player.IsFlipping) return "Let the flip finish. Level the board before touchdown.";
        if (!player.IsOnFloor() && player.Velocity.Y < 0) return $"Tap {Key(4)} now. Finishing the flip fires Ice Lance.";
        if (player.RepeatSlot >= 0) return "Next shows repeat power (minimum 25%). Switch tricks or wait for full power.";
        if (player.Position.X < 220) return $"Ride {Key(1)} to collect crystals. Hold {Key(2)} to charge a jump.";
        if (segment == 0 && world.Defeated == 0)
            return $"Practice target ahead. Charge {Key(2)}, release, then tap {Key(4)} to attack.";
        if (!_landed && segment < 5) return $"Charge {Key(2)} fully. Release, tap {Key(4)} and land level.";
        if (segment == 3) return "Collect crystals as you ride. Extraction banks your cargo.";
        if (segment == 6) return "A fall returns you to a beacon. Destruction costs half your carried resources.";
        return "";
    }

    public void Notify(string text, float duration = 2f)
    {
        _notice.Text = text;
        _notice.Visible = true;
        _remaining = duration;
    }

    public override void _Process(double delta)
    {
        if (_remaining <= 0) return;
        _remaining -= (float)delta;
        _notice.Visible = _remaining > 0;
    }

    public void ShowRespawnMessage()
    {
        var world = GetParent<World>();
        var hint = world.ActiveLevel.TileGenerator.ActiveTiles[world.SegmentIndex].CrossingHint;
        Notify(hint.Length > 0 ? hint : "Respawned", 2.6f);
    }

    public void UpdatePlayerState(PlayerController player)
    {
        _bar.UpdateState(player);
        var world = GetParentOrNull<World>();
        if (world != null)
        {
            if (_guide != null)
            {
                _guide.Text = Lesson(world, player);
                _guide.Visible = _controls.Hints && _guide.Text.Length > 0;
            }
            int raw = world.GetTotalCollectedMinerals();
            if (raw != _lastRaw || world.ScrapCollected != _lastScrap)
            {
                _lastRaw = raw;
                _lastScrap = world.ScrapCollected;
                string minerals = raw == 0 ? "0 minerals" : world.GetCollectedMineralSummary();
                _cargo.Text = $"◆   {minerals}   /   {_lastScrap} scrap";
            }
            if (Time.GetTicksMsec() >= _nextEffects)
            {
                _nextEffects = Time.GetTicksMsec() + 100;
                _effects.Text = string.Join("\n",player.CurrentEffects().Take(3).Select(effect => $"▶   {effect}"));
            }
            _objective.Text = world.ProgressText();
            if (world.EventStatus().Length > 0) _objective.Text += "\n" + world.EventStatus();
            if (_lastSegment != world.SegmentIndex)
            {
                _lastSegment = world.SegmentIndex;
                var tile = world.ActiveLevel.TileGenerator.ActiveTiles[_lastSegment];
                var hint = tile.CrossingHint;
                if (tile.Event == RideEvent.Lockdown && world.Events.Pending(_lastSegment))
                    hint = "Force field ahead   •   Prepare to fight";
                if (tile.Transition) hint = $"Entering {MissionRoute.Regions[(int)tile.Zone].Name}";
                if (hint.Length > 0) Notify(hint, 2.6f);
            }
        }
        if (world?.TimedOut == true)
            Notify("Time expired   •   Space for results");
        else if (world != null && world.IsMissionComplete())
            Notify("Extracted   •   Space for results");
        else if (player.IsDead)
            Notify("Destroyed   •   Respawning…");
        else if (world != null && !_gateAnnounced && world.CanExtract())
        {
            _gateAnnounced = true;
            if (world.Defeated > 0 || world.GetTotalCollectedMinerals() > 0)
                Notify("Gate unlocked   •   Ride right to extract");
        }
    }
}
