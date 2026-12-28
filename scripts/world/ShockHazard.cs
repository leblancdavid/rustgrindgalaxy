using Godot;

public partial class ShockHazard : Area2D
{
    [Export] public int ContactDamage = 1;

    private Polygon2D _visual = null!;
    public float Suppressed;
    internal bool Broken { get; private set; }
    internal void Break()
    {
        Broken = true;
        QueueFree();
    }

    public override void _PhysicsProcess(double delta) => Suppressed = Mathf.Max(0, Suppressed - (float)delta);

    public override void _Ready()
    {
        AddToGroup("breakables");
        _visual = GetNode<Polygon2D>("Visual");
        var glow = RectGlow.CreateGlow(24f, 16f, ZIndex + 1);
        AddChild(glow);
        Shadow.Attach(this).MaxAlpha = 0.3f;
        BodyEntered += OnBodyEntered;
    }

    public void SetTheme(string paletteKey)
    {
        _visual.Color = paletteKey switch
        {
            "rocky" => new Color(0.839f, 0.564f, 0.203f, 0.95f),
            "frozen" => new Color(0.505f, 0.839f, 0.98f, 0.95f),
            "derelict" => new Color(0.733f, 0.423f, 0.858f, 0.95f),
            _ => new Color(0.984f, 0.776f, 0.243f, 0.95f),
        };
    }

    private void OnBodyEntered(Node2D body)
    {
        if (!IsQueuedForDeletion() && body is PlayerController player)
        {
            if (Suppressed <= 0) player.ReceiveHit(ContactDamage, null, hazard: true);
        }
    }
}
