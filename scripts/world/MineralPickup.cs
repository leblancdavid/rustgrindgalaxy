using Godot;

public partial class MineralPickup : Area2D
{
    [Export] public MineralType Mineral = MineralType.Cinder;
    [Export] public int Amount = 1;
    internal System.Action Collected { get; set; }
    internal bool IsCollected { get; private set; }
    private ulong _pullFrame = ulong.MaxValue;
    internal bool IsMagnetizing => _pullFrame == Engine.GetPhysicsFrames();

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

    internal void PullToward(Vector2 target, float distance)
    {
        _pullFrame = Engine.GetPhysicsFrames();
        GlobalPosition = GlobalPosition.MoveToward(target, distance);
    }

    private void OnBodyEntered(Node2D body)
    {
        if (IsQueuedForDeletion() || body is not PlayerController player || player.IsDead)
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
