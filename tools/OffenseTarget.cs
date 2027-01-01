using Godot;

// Test-only target. Keep EnemyBase damage, statuses and physics; replace the
// patrol decisions and loot drops so each socket sees the same encounter.
public partial class OffenseTarget : EnemyBase
{
    public bool OnDeck { get; set; }
    public bool RespondToHits { get; set; }
    public float Travel { get; set; }
    // Fresh targets can receive a setup without losing any HP.
    public bool HasSetup => SlowRemaining > 0 || Judgment > 0;

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = OnDeck ? 1u : 0u;
        // EnemyBase reads this node by name to locate the feet for ground effects.
        AddChild(new CollisionShape2D { Name = "CollisionShape2D", Shape = new RectangleShape2D { Size = new(20,32) } });
        base._Ready();
    }

    protected override bool IsHoverMover() => !OnDeck;

    protected override void UpdateState(float dt)
    {
        if (RespondToHits && CurrentState == EnemyState.Stagger)
        {
            base.UpdateState(dt);
            return;
        }
        Velocity = new(Travel, OnDeck ? 20 : 0);
        if (Velocity != Vector2.Zero) MoveAndSlide();
    }

    // Keep defeated targets available for HP and kill counts until trial reset.
    protected override void Die()
    {
        SetState(EnemyState.Dead);
        Player?.SpreadSpores(this);
    }

    public void FollowUp() => Player.HitMob(this, 2, ability: "benchmark");
}
