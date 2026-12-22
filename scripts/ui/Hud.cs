using Godot;

public partial class Hud : CanvasLayer
{
    private ModuleBar _bar = null!;
    private Label _notice = null!;
    private float _remaining;
    private bool _gateAnnounced;
    private bool _paused;

    public override void _Ready()
    {
        _bar = GetNode<ModuleBar>("ModuleBar");
        _notice = GetNode<Label>("Notice");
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

    public void ShowRespawnMessage() => Notify("Respawned");
    public void ShowPausePrompt()
    {
        _paused = true;
        var world = GetParent<World>();
        Notify($"Paused   •   Minerals {world.GetTotalCollectedMinerals()}/{world.MissionMaterialTarget}   •   Scrap {world.ScrapCollected}\nEsc: resume    Space: abandon cargo");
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
        if (world != null && world.IsMissionComplete())
            Notify("Extracted   •   Space for results");
        else if (player.IsDead)
            Notify(world != null && world.IsRestartReady() ? "Destroyed   •   Space for results" : "Destroyed");
        else if (world != null && !_gateAnnounced && world.CanExtract())
        {
            _gateAnnounced = true;
            Notify("Gate unlocked   •   Ride right to extract");
        }
    }
}
