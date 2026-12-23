using Godot;

public partial class Hud : CanvasLayer
{
    private ModuleBar _bar = null!;
    private Label _notice = null!;
    private float _remaining;
    private bool _gateAnnounced;
    private readonly Label _cargo = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private int _lastSegment = -1;
    private readonly Label _objective = new() { HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = Control.MouseFilterEnum.Ignore };

    public override void _Ready()
    {
        _bar = GetNode<ModuleBar>("ModuleBar");
        _notice = GetNode<Label>("Notice");
        AddChild(_cargo);
        _cargo.Position = new(18,14);
        _cargo.AddThemeFontSizeOverride("font_size",14);
        _cargo.AddThemeConstantOverride("outline_size",4);
        _cargo.AddThemeColorOverride("font_outline_color",new Color("091224"));
        _cargo.Modulate = new("ffda96");
        AddChild(_objective);
        _objective.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _objective.OffsetLeft = -580;
        _objective.OffsetRight = -18;
        _objective.OffsetTop = 14;
        _objective.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _objective.AddThemeFontSizeOverride("font_size", 14);
        _objective.AddThemeConstantOverride("outline_size", 4);
        _objective.AddThemeColorOverride("font_outline_color", new Color("091224"));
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
            _cargo.Text = $"Cargo   {world.GetTotalCollectedMinerals()} minerals   ·   {world.ScrapCollected} scrap\nEsc   Pause";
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
            Notify(world != null && world.IsRestartReady() ? "Destroyed   •   Space for results" : "Destroyed");
        else if (world != null && !_gateAnnounced && world.CanExtract())
        {
            _gateAnnounced = true;
            if (world.Defeated > 0 || world.GetTotalCollectedMinerals() > 0)
                Notify("Gate unlocked   •   Ride right to extract");
        }
    }
}
