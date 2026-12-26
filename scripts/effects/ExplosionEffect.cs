using Godot;

public partial class ExplosionEffect : AnimatedSprite2D
{
    [Export] public int DamageRadius { get; set; } = 0;
    [Export] public int DamageAmount { get; set; } = 0;

    private Area2D? _hitbox;
    internal EnemyBase? SourceHull { get; private set; }

    internal void SpawnFrom(EnemyBase enemy)
    {
        // The mission view copies a few mesh references during NodeAdded.
        SourceHull = enemy;
        enemy.GetParent().AddChild(this);
        SourceHull = null;
        GlobalPosition = enemy.GlobalPosition;
    }

    public override void _Ready()
    {
        Scale = new Vector2(0.21f, 0.21f);
        ZIndex = 10;

        if (DamageRadius > 0)
        {
            _hitbox = new Area2D();
            _hitbox.CollisionMask = 2;
            var shape = new CollisionShape2D();
            shape.Shape = new CircleShape2D { Radius = DamageRadius };
            _hitbox.AddChild(shape);
            AddChild(_hitbox);
            _hitbox.BodyEntered += OnBodyEntered;
        }

        var timer = new Timer();
        timer.WaitTime = 1.0;
        timer.OneShot = true;
        timer.Autostart = true;
        timer.Timeout += QueueFree;
        AddChild(timer);

        // MissionView3D hides the sprite, but still uses this node's
        // transform, damage area and timer to drive the blast.
        if (Visible)
        {
            BuildSpriteFrames();
            Play();
        }
    }

    private void BuildSpriteFrames()
    {
        var dir = "res://animations/explosions/Explosion_1/";
        var frames = new SpriteFrames();
        if (!frames.HasAnimation("default"))
            frames.AddAnimation("default");
        frames.SetAnimationLoop("default", false);
        frames.SetAnimationSpeed("default", 10.0);
        for (var i = 1; i <= 10; i++)
        {
            var tex = GD.Load<Texture2D>($"{dir}Explosion_{i}.png");
            if (tex != null)
                frames.AddFrame("default", tex, 0.1f);
        }
        if (frames.GetFrameCount("default") > 0)
            SpriteFrames = frames;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (DamageAmount <= 0)
            return;

        if (body is PlayerController player)
        {
            player.TakeDamage(DamageAmount);
        }
    }
}
