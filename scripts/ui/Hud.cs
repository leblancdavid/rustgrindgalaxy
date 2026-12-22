using Godot;

public partial class Hud : CanvasLayer
{
    private ModuleBar _bar = null!;
    private Label _notice = null!;
    private float _remaining;
    private bool _gateAnnounced;
    private bool _paused;
    private int _lastSegment = -1;
    private readonly Label _objective = new() { HorizontalAlignment = HorizontalAlignment.Right, MouseFilter = Control.MouseFilterEnum.Ignore };

    public override void _Ready()
    {
        _bar = GetNode<ModuleBar>("ModuleBar");
        _notice = GetNode<Label>("Notice");
        AddChild(_objective);
        _objective.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _objective.OffsetLeft = -354;
        _objective.OffsetRight = -12;
        _objective.OffsetTop = 9;
        _objective.AddThemeFontSizeOverride("font_size", 11);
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
    public void ShowPausePrompt()
    {
        _paused = true;
        var world = GetParent<World>();
        Notify($"Paused   •   Minerals {world.GetTotalCollectedMinerals()}   •   Scrap {world.ScrapCollected}\nEsc: resume    Space: abandon cargo");
    }

    public void UpdatePlayerState(PlayerController player)
    {
        _bar.UpdateState(player);
        var world = GetParentOrNull<World>();
        if (player.CanProcess() && _paused)
        {
            _remaining = 0;
            _notice.Visible = false;
            _paused = false;
        }
        if (world != null)
        {
            _objective.Text = world.ProgressText();
            if (_lastSegment != world.SegmentIndex)
            {
                _lastSegment = world.SegmentIndex;
                var hint = world.ActiveLevel.TileGenerator.ActiveTiles[_lastSegment].CrossingHint;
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
