using Godot;
using System.Collections.Generic;
using static TrickEffect;

public partial class PlayerController
{
    private readonly HashSet<ulong> _struck = new();
    private float _landingArmor;
    private bool _olliePending;
    private bool HoldingGrab => IsGrabbing && _activeTrickPhase == TrickPhase.Active;
    public int TrickArmor => LegacyArmor + (Shielded ? 1 : 0);
    private int LegacyArmor => HoldingGrab && _grabEffects.GrabShield > 0
        ? Mathf.Max(1, Mathf.RoundToInt(_grabEffects.GrabShield))
        : _landingArmor > 0 || _railArmorTimeRemaining > 0 || _guard > 0 ||
          (IsFlipping && _trickElapsed < _flipEffects.FlipGuardSeconds + 0.4f * Power(GuardFrame)) ||
          (IsGrabbing && _activeTrickPhase == TrickPhase.Recovery && Power(HeatedBrace) > 0) ? 1 : 0;
    public float StrikeRadius => IsFlipping || IsGrinding
        ? (IsFlipping ? 36 + 18 * Power(ArcWidth) + 7 * Power(PrecisionArc) : 25) * (1 + Stats["strike_radius"])
        : OverclockActive ? 27 : 0;
    public event System.Action<Vector2, float, Color> CombatPulse;
    public event System.Action<EnemyBase, Vector2, int, int, int, MineralType?, bool, bool, Vector2> DamageDealt;
    internal event System.Action<float, string> HullFeedback;
    // Capture the defense before a one-shot guard is spent or a hit ends a channel.
    internal readonly record struct HullStrike(Vector2 Direction, MineralType? Element,
        Vector2? Round, float Through, MineralType? Guard = null, bool Braced = false, bool ShieldBroken = false,
        string Cause = "");
    internal event System.Action<HullStrike> HullImpact;
    internal event System.Action<Vector2, Vector2> Intercepted;

    private void UpdateStrikes()
    {
        if (!CanStrike) return;
        var radius = StrikeRadius;
        var mobs = GetTree().GetNodesInGroup("mobs");
        foreach (var node in mobs)
            if (node is EnemyBase enemy && GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition) <= radius * radius)
                TryStrike(enemy);
    }

    // The contact callback and proximity sweep can both see the same hit.
    public void TryStrike(EnemyBase enemy)
    {
        if (!CanStrike || enemy.CurrentHealth <= 0 || !_struck.Add(enemy.GetInstanceId())) return;
        var flip = IsFlipping;
        var grind = IsGrinding;
        // A mixed strike is one hit for criticals and marks. Scale only each mineral's share.
        float damage = 0, elemental = 0;
        MineralType? mineral = null;
        void Add(float amount, MineralType type)
        {
            if (amount <= 0) return;
            mineral ??= type;
            damage += amount;
            elemental += amount * Stats.ElementBonus(type);
        }
        if (flip)
        {
            Add(_flipEffects.FlipDamage, MineralType.Cinder);
            damage = Mathf.Max(1, damage);
            Add(Power(ArcWidth) * .8f, MineralType.Azure);
            Add(Power(ComboCharge), MineralType.Solar);
            if (enemy.CurrentHealth * 2 <= enemy.MaxHealth) Add(3 * Power(VoidExecution), MineralType.Umbra);
        }
        if (grind)
        {
            Add(_resolvedEffects.GrindContactDamage, MineralType.Cinder);
            damage = Mathf.Max(1, damage);
            Add(Power(VoidShredLine), MineralType.Umbra);
            Add(_railCharge, MineralType.Solar);
            _railCharge = 0;
        }
        var amount = Mathf.Max(OverclockActive ? 2 : 1, damage);
        Callable.From(() =>
        {
            if (!IsInstanceValid(enemy) || enemy.CurrentHealth <= 0 || enemy.IsQueuedForDeletion()) return;
            if (!HitMob(enemy, amount, mineral, elementalBonus: elemental / amount, ability: "strike",
                family: flip ? ModuleType.Flip : grind ? ModuleType.Grind : ModuleType.Ultimate)) return;
            ShowAttack("strike", RiderCenter, AimPoint(enemy), life: .21f, tint: mineral.HasValue
                ? EquipmentArt.Mineral(mineral.Value) : Colors.LightCyan);
            if (flip) FlipHit(enemy);
            if (grind) RailHit(enemy);
        }).CallDeferred();
    }

    internal bool HitMob(EnemyBase enemy, float amount, MineralType? mineral = null, bool periodic = false,
        float? elementalBonus = null, Vector2? incoming = null, string? ability = null, ModuleType family = ModuleType.Ollie)
    {
        var before = enemy.CurrentHealth;
        if (before <= 0 || enemy.IsQueuedForDeletion()) return false;
        float bonus = (elementalBonus ?? Stats.ElementBonus(mineral)) + Stats.FamilyDamage(family);
        if (!periodic && AirFlips > 0 && family is ModuleType.Flip or ModuleType.Grab or ModuleType.Grind)
            bonus += Stats["air_flip_damage"];
        amount = ScaleHit(enemy, amount, bonus, periodic, out bool critical);
        // A regular hit can detonate an Ultimate mark long after the cast.
        // Award only the HP that hit would have taken on its own.
        int chargeLimit = before;
        if (enemy.Judgment > 0)
        {
            if (enemy.JudgmentFamily == ModuleType.Ultimate)
                chargeLimit = Mathf.FloorToInt(enemy.DamageRemainder + amount * _attackScale + .00001f);
            amount += enemy.ConsumeJudgment() * (1 + Stats.DamageBonus(MineralType.Lumen) + Stats.FamilyDamage(enemy.JudgmentFamily));
        }
        enemy.DamageRemainder += amount * _attackScale;
        int whole = Mathf.FloorToInt(enemy.DamageRemainder + .00001f);
        enemy.DamageRemainder -= whole;
        if (whole < 1) return false;
        // Use one contact direction for the impulse, articulated pose and debris,
        // including relays and wells that strike from the far side of the target.
        var point = AimPoint(enemy);
        var direction = incoming ?? (periodic ? Vector2.Up : (_visual==null ? GlobalPosition : RiderCenter).DirectionTo(point));
        enemy.ReceiveBlow(whole,direction,periodic);
        if (enemy.CurrentHealth >= before) return false;
        int dealt = before - enemy.CurrentHealth;
        // Complete and delayed hits can land after the active timer expires.
        if (family != ModuleType.Ultimate) ChargeUltimate(.05f * Mathf.Min(dealt, chargeLimit) / _attackScale);
        Diagnostics?.Hit(enemy,dealt,ability ?? (periodic ? "periodic" : "other"));
        DamageDealt?.Invoke(enemy, point, dealt, enemy.CurrentHealth, enemy.MaxHealth, mineral, critical, periodic, direction);
        float leech = Mathf.Min(_leechBudget, dealt * Buff("leech"));
        _leechBudget -= leech;
        Repair(dealt * ((periodic ? 0 : Stats["life_leech"]) + Consume("siphon")) + leech);
        return true;
    }

    private void Burst(float damage, float radius, Color tint, MineralType mineral, System.Action<EnemyBase> onHit = null,
        ModuleType family = ModuleType.Ollie)
    {
        if (damage <= 0) return;
        radius *= 1 + Stats["explosion_radius"];
        ShowAttack("burst", RiderCenter, RiderCenter, radius, .33f, tint: tint);
        var mobs = GetTree().GetNodesInGroup("mobs");
        foreach (var node in mobs)
            if (node is EnemyBase enemy && GlobalPosition.DistanceSquaredTo(enemy.GlobalPosition) <= radius * radius)
                if (HitMob(enemy, Mathf.Max(1, damage), mineral, family:family)) onHit?.Invoke(enemy);
    }

    // Keep the last technique of each family for its pending landing effects.
    private float Power(TrickEffect effect) => effect switch
    {
        >= ImpactRelease and <= ThreatFade => _grabEffects[effect],
        >= FlipImpact and <= ThreatCut => _flipEffects[effect],
        _ => _resolvedEffects[effect]
    };
    private float _guard, _control, _threat, _salvage, _touchdownRecovery;
    private bool _grabPending, _flipPending;
    private float _grabSpeed, _grabEntrySpeed, _landingSpeed;
    private float AirControl => 1 + (_control > 0 ? 0.65f : 0)
        + (IsFlipping ? 0.5f * Power(DriftGuard) + 0.35f * Power(RotationControl) : 0)
        + (HoldingGrab ? 0.45f * Power(SoftfallField) + 0.4f * Power(StableFloat) : 0)
        + (_olliePending && Velocity.Y > 0 ? 0.55f * Power(GhostDescent) : 0);
    private float LandingBonus => (_olliePending ? 10 * Power(StabilizedTouchdown) + 5 * Power(GhostDescent) : 0)
        + (_flipPending ? 9 * Power(PrecisionArc) : 0)
        + (_grabPending ? 10 * Power(MomentumCushion) : 0);
    public bool ThreatReduced => _threat > 0 || Buff("threat_fade") > 0;
    // One timer covers the evade and its recovery. Short hops, rail catches
    // and Relay cannot refresh a guaranteed evade while this timer runs.
    internal const float MaxEvadeSeconds = .6f, EvadeRecovery = .3f;
    private float _evadeReadyIn;
    public bool Evading => _evadeReadyIn > EvadeRecovery + .00001f;
    private void StartEvade(float seconds)
    {
        if (seconds > 0 && _evadeReadyIn <= 0)
            _evadeReadyIn = Mathf.Min(MaxEvadeSeconds, seconds) + EvadeRecovery;
    }

    public float SalvagePower => Mathf.Max(Buff("magnet"), Mathf.Max(_salvage > 0 ? 1 : 0,
        Mathf.Max(IsGrinding ? Power(SalvageSweep) : 0, HoldingGrab ? Power(ScavengerHold) : 0)));
    // Two rider lengths, measured from the suit rather than the board pivot.
    [Export] public float MineralPickupRadius { get; set; } = 96;
    public float AttractionRadius => (MineralPickupRadius + Mathf.Max(45 * SalvagePower, Buff("magnet_radius"))) * (1 + Stats["pickup_radius"]);
    private void Guard(float duration) => _guard = Mathf.Max(_guard, duration);
    private void ControlFor(float duration) => _control = Mathf.Max(_control, duration);

    private void Repair(float amount)
    {
        if (amount <= 0 || _life >= _capacity || IsDead) return;
        float before = _life;
        _life = Mathf.Min(_capacity, _life + amount * (1 + Stats["healing_received"]));
        HullFeedback?.Invoke(_life - before, "repair");
    }

    private bool MobNearby(float radius)
    {
        foreach (var node in GetTree().GetNodesInGroup("mobs"))
            if (node is EnemyBase enemy && enemy.CurrentHealth > 0 && GlobalPosition.DistanceTo(enemy.GlobalPosition) <= radius)
                return true;
        return false;
    }

    private void BreakNearby(float power)
    {
        if (power <= 0) return;
        var radius = (40 + power * 30) * (1 + Stats["break_radius"]);
        CombatPulse?.Invoke(RiderCenter, radius, Colors.Orange);
        foreach (var node in GetTree().GetNodesInGroup("breakables"))
        {
            if (node is not Node2D item || GlobalPosition.DistanceTo(item.GlobalPosition) > radius) continue;
            if (item is ShockHazard trap) trap.Break();
            if (item is LootProp loot) loot.CollectAndShatter(this);
        }
    }

    private void TickEffects(float dt)
    {
        _guard = Mathf.Max(0, _guard - dt);
        _control = Mathf.Max(0, _control - dt);
        _evadeReadyIn = _evadeReadyIn > dt + .00001f ? _evadeReadyIn - dt : 0;
        _threat = Mathf.Max(0, _threat - dt);
        _salvage = Mathf.Max(0, _salvage - dt);
        _touchdownRecovery = Mathf.Max(0, _touchdownRecovery - dt);
        if (HoldingGrab && Power(DarkSiphonHold) > 0 && MobNearby(65)) Guard(0.25f * Power(DarkSiphonHold));
        if (!IsDead)
        {
            var center = RiderCenter;
            float radius = AttractionRadius;
            float step = Mathf.Max(450,Velocity.Length()*1.6f) * dt * (1 + Stats["pickup_speed"]);
            foreach (var node in GetTree().GetNodesInGroup("salvage"))
                if (node is MineralPickup item && (item.IsMagnetizing || item.GlobalPosition.DistanceSquaredTo(center) <= radius*radius))
                    item.PullToward(this,center,step);
        }
        TickRailEffects(dt);
    }

    private void BeginOllie()
    {
        if (Diagnostics != null) Diagnostics.Stats.Jumps++;
        _sounds.Play(GameAudio.Cue.Jump);
        _olliePending = true;
        StartEvade(.24f * Power(EvasiveLift));
        ControlFor(0.45f * Power(AirCorrectionWindow));
        Burst(Power(FrostLaunchEdge), 48, Colors.SkyBlue, MineralType.Azure);
    }

    private void LandingEffects()
    {
        if (_olliePending)
        {
            _landingArmor = _resolvedEffects.LandingArmorSeconds + 0.38f * Power(SafeLandingPlating);
            _touchdownRecovery = 0.35f * Power(StabilizedTouchdown);
            if (Power(SiphonImpactGuard) > 0 && MobNearby(72)) Guard(0.7f * Power(SiphonImpactGuard));
            if (_landingSpeed >= 260) BreakNearby(Power(BreachKick));
            Repair(Power(RecoveryPulse));
            _salvage = Mathf.Max(_salvage, 1.5f * Power(SalvageStep));
            Burst(_resolvedEffects.LandingDamage, 56, Colors.Orange, MineralType.Cinder);
            Burst(Power(SporeKickback), 64, Colors.YellowGreen, MineralType.Verdant, e => e.Distract(0.55f * Power(SporeKickback)));
            Burst(Power(MomentumDischarge) * (1 + Mathf.Min(3, Mathf.Abs(Velocity.X) / 130)), 60, Colors.Gold, MineralType.Solar);
            Burst(Power(PrecisionLandingPulse) * 2, 68, Colors.LightYellow, MineralType.Lumen);
            Burst(Power(VoidDrop) * (_life * 2 <= _capacity ? 4 : 2), 56, Colors.Violet, MineralType.Umbra);
        }
        if (!_grabPending) return;
        Guard(0.35f * Power(HeatedBrace));
        BreakNearby(Power(BurnthroughDrop));
        Burst(2 * Power(ImpactRelease), 52, Colors.Orange, MineralType.Cinder, family:ModuleType.Grab);
        Burst(2 * Power(RadiantFlareRelease), 70, Colors.LightYellow, MineralType.Lumen, family:ModuleType.Grab);
        if (_grabSpeed >= 120) Burst(3 * Power(ShockSnapRelease), 74, Colors.Gold, MineralType.Solar, family:ModuleType.Grab);
    }

    private void ReleaseGrab()
    {
        _grabPending = true;
        _grabSpeed = Velocity.Length();
        if (Velocity.X * _grabEntrySpeed >= 0 && Mathf.Abs(Velocity.X) < Mathf.Abs(_grabEntrySpeed))
            _pendingBoostImpulse.X += (_grabEntrySpeed - Velocity.X) * Mathf.Min(1, Power(MomentumPreserve));
        Guard(0.24f * Power(HeatedBrace));
        ControlFor(0.45f * Power(MomentumCushion));
        _salvage = Mathf.Max(_salvage, 1.2f * Power(ScavengerHold));
        _threat = Mathf.Max(_threat, 1.5f * Power(ThreatFade));
        if (MobNearby(65)) Guard(0.6f * Power(DarkSiphonHold));
        Repair(Power(RepairGrip));
        Burst(_grabEffects.GrabReleaseDamage, 64, new Color("57edb6"), MineralType.Verdant, family:ModuleType.Grab);
        Burst(Power(ColdWakeRelease), 72, Colors.SkyBlue, MineralType.Azure,
            e => Chill(e,1.5f * Power(ColdWakeRelease) * (1 + Stats["chill_duration"])), ModuleType.Grab);
        Burst(Power(VoidDropField) * (MobNearby(34) ? 4 : 2), 56, Colors.Violet, MineralType.Umbra, family:ModuleType.Grab);
    }

    private void FlipHit(EnemyBase enemy)
    {
        Repair(Power(RepairOnHit));
        Guard(0.45f * Power(SiphonVeil));
        ChargeUltimate(0.12f * Power(ComboCharge));
        enemy.Distract(1.1f * Power(ThreatCut));
        if (Power(CausticSlice) > 0)
            enemy.ApplyCorrosion(null,1,Mathf.Max(1, Mathf.RoundToInt(3 * Power(CausticSlice))),.35f,ModuleType.Flip);
        if (GD.Randf() < Power(ScrapShear) * 0.6f)
            LootPickup.Spawn(enemy.GetParent(), enemy.GlobalPosition, this, LootPickupType.Scrap, MineralType.Cinder, 1);
        _pendingBoostImpulse.X += Mathf.Sign(Velocity.X) * 40 * Power(AggroFlipCarry);
        if (Power(RadiantCutline) <= 0) return;
        var direction = Mathf.Sign(enemy.GlobalPosition.X - GlobalPosition.X);
        if (direction == 0) direction = _facing;
        foreach (var node in GetTree().GetNodesInGroup("mobs"))
        {
            if (node is not EnemyBase other || other == enemy) continue;
            var offset = other.GlobalPosition - enemy.GlobalPosition;
            if (offset.X * direction is >= 0 and <= 100 && Mathf.Abs(offset.Y) <= 18)
            {
                ShowAttack("cut", AimPoint(enemy), AimPoint(other), life: .22f, tint: Colors.LightYellow, relayed: true);
                HitMob(other, Mathf.Max(1, 2 * Power(RadiantCutline)), MineralType.Lumen, incoming: offset.Normalized(), family:ModuleType.Flip);
            }
        }
    }
}
