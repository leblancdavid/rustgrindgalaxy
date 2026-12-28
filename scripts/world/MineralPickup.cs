using Godot;

public partial class MineralPickup : Area2D
{
    [Export] public MineralType Mineral = MineralType.Cinder;
    [Export] public int Amount = 1;
    internal System.Action Collected { get; set; }
    internal bool IsCollected { get; private set; }
    internal bool Concealed { get; set; }
    internal bool IsMagnetizing { get; private set; }

    private Sprite2D _visual = null!;

    public override void _Ready()
    {
        AddToGroup("salvage");
        _visual = GetNode<Sprite2D>("Visual");
        var sprite = LootVisuals.PickMineral();
        _visual.Texture = sprite.Art;
        _visual.Scale = Vector2.One * LootVisuals.PickupVisualScale;
        LootVisuals.AttachGlow(_visual, sprite);
        UpdateVisual();
        BodyEntered += OnBodyEntered;
    }

    public void SetMineral(MineralType mineral)
    {
        Mineral = mineral;
        UpdateVisual();
    }

    internal void PullToward(PlayerController rider, Vector2 target, float distance)
    {
        if (IsQueuedForDeletion()) return;
        // Stay locked on a fast pass. A flip can put the posed pack outside
        // the upright physics body, so also credit arrival at the suit.
        IsMagnetizing = true;
        GlobalPosition = GlobalPosition.MoveToward(target, distance);
        if (GlobalPosition.DistanceSquaredTo(target) <= 8*8) OnBodyEntered(rider);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (IsCollected || IsQueuedForDeletion() || body is not PlayerController player || player.IsDead)
        {
            return;
        }

        IsCollected = true;
        var world = player.GetParentOrNull<World>();
        world?.CollectMineral(Mineral, Amount);
        Collected?.Invoke();
        QueueFree();
    }

    private void UpdateVisual()
    {
        if (_visual != null)
        {
            _visual.Modulate = LevelColorPalette.GetMineralLight(Mineral);
        }
    }
}
