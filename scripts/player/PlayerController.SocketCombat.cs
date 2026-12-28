using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class PlayerController
{
    public readonly record struct AttackCue(string Id, Vector2 From, Vector2 To, float Radius,
        float Lifetime, Color Tint, bool Ultimate, bool Follow, bool Miss, bool Activation,
        bool Relayed = false, Node2D? Target = null, bool Held = false);
    public event System.Action<AttackCue> AttackShown;
    internal event System.Action<EnemyBase> ChillApplied;

    private void Chill(EnemyBase enemy, float seconds)
    {
        enemy.Chill(seconds);
        ChillApplied?.Invoke(enemy);
    }

    // Raider origins sit at the floor. Aim at the center of the hurt area instead.
    internal static Vector2 AimPoint(EnemyBase e) => e.GlobalPosition + (e is RaiderEnemy ? Vector2.Up * 16 : Vector2.Zero);

    // Match the model's lift along the visual container's up axis, including flips.
    internal Vector2 RiderCenter => _visual.GlobalPosition + Vector2.Up.Rotated(_visualContainer.GlobalRotation) * 5;

    private void ShowAttack(string id, Vector2 from, Vector2 to, float radius = 0, float life = .28f,
        bool follow = false, bool miss = false, Color tint = default, bool activation = false,
        bool relayed = false, Node2D? target = null, bool held = false)
    {
        AttackShown?.Invoke(new(id, from, to, radius, life, tint, _castingUltimate, follow, miss, activation,
            relayed, target, held));
    }

    private IEnumerable<EnemyBase> Nearby(float range, Vector2? origin = null)
    {
        var center = origin ?? GlobalPosition;
        foreach (var node in GetTree().GetNodesInGroup("mobs"))
            if (node is EnemyBase e && e.CurrentHealth > 0 && !e.IsQueuedForDeletion()
                && center.DistanceSquaredTo(e.GlobalPosition) <= range * range) yield return e;
    }

    private EnemyBase Aim(bool ahead = false, bool wounded = false, System.Func<EnemyBase, bool> eligible = null,
        float rangeScale = 1)
    {
        var candidates = Nearby(Stats.TargetRange * rangeScale)
            .Where(e => eligible == null || eligible(e))
            .Where(e => !ahead || (e.GlobalPosition.X - GlobalPosition.X) * GetVisualTravelDirection() > 0)
            .OrderBy(e => wounded ? (float)e.CurrentHealth / e.MaxHealth : e == _lock && Buff("lock") > 0 ? -1 : 0)
            .ThenBy(e => GlobalPosition.DistanceSquaredTo(e.GlobalPosition));
        return candidates.FirstOrDefault(VisibleTarget);
    }

    private bool VisibleTarget(EnemyBase enemy)
    {
        using var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition + Vector2.Up * 12, AimPoint(enemy), 1);
        using var result = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        return result.Count == 0;
    }

    private float ScaleHit(EnemyBase e, float damage, float elementalBonus, bool periodic, out bool critical)
    {
        float bonus = Stats["all_damage"] + elementalBonus;
        if (periodic) bonus += Stats["damage_over_time"];
        if (e.SlowRemaining > 0) bonus += Stats["chilled_damage"];
        if (e.AcidTicks > 0) bonus += Stats["corroded_damage"];
        if (e.AirTarget) bonus += Stats["air_target_damage"];
        if (e.CurrentHealth < .3f * e.MaxHealth) bonus += Stats["execution_damage"];
        if (_life * 2 < _capacity) bonus += Stats["low_life_damage"];
        if (Velocity.Length() > MoveSpeed) bonus += Stats["high_speed_damage"];
        if (Shielded) bonus += Stats["shielded_damage"];
        if (e.Marked > 0) bonus += Stats["marked_damage"];
        if (e.Curse > 0) bonus += e.CurseStrength;
        critical = Stats["critical_chance"] > 0 && GD.Randf() < Stats["critical_chance"];
        if (critical)
            damage *= 1.5f + Stats["critical_damage"];
        float extra = e.Judgment * (1 + Stats.DamageBonus(MineralType.Lumen));
        e.Judgment = 0;
        float hit = damage * (1 + bonus);
        if (PracticeFeedback && _firstHit == 0) _firstHit = hit * _attackScale;
        return hit + extra;
    }

    private sealed class Zone
    {
        public Vector2 Point;
        public float Until, Next, Strength, Radius, Pull;
        public SubmoduleActive Attack;
    }
    private readonly List<Zone> _zones = new();
    // Sequence the sounds on the socket clock so inventory and pause freeze
    // flight. These accents follow the cast without delaying damage.
    private readonly List<(float At, float X, bool Mortar)> _impactSounds = new();

    private void WakeSplash(Vector2 point)
    {
        // Let droplets fall through gaps silently. Estimate flight from the
        // board to the first solid surface under the cast.
        using var ray = PhysicsRayQueryParameters2D.Create(point + Vector2.Up*4, point + Vector2.Down*720, 1);
        using var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        if (hit.Count == 0) return;
        float height = ((Vector2)hit["position"]).Y - ray.From.Y;
        float flight = (Mathf.Sqrt(310*310 + 2*1100*height) - 310) / 1100;
        _impactSounds.Add((_clock + flight, point.X, false));
    }

    private void TickZones()
    {
        for (int i = _impactSounds.Count - 1; i >= 0; i--)
        {
            var sound = _impactSounds[i];
            if (_clock < sound.At) continue;
            _impactSounds.RemoveAt(i);
            float dx = sound.X - GlobalPosition.X;
            if (sound.Mortar) _sounds?.MortarImpact(dx);
            else _sounds?.Play(GameAudio.Cue.WakeDrop, dx:dx);
        }
        for (int i = _zones.Count - 1; i >= 0; i--)
        {
            var z = _zones[i];
            if (z.Until <= _clock) { _zones.RemoveAt(i); continue; }
            if (_clock < z.Next) continue;
            z.Next += .2f;
            bool gravity = z.Attack.Id == "gravity_well";
            float radius = z.Radius;
            foreach (var e in Nearby(radius, z.Point))
            {
                if (gravity && e.CanProcess()) e.MoveAndCollide((z.Point - e.GlobalPosition).LimitLength(12 * z.Pull));
                HitMob(e, .55f * z.Strength, z.Attack.Mineral, true, incoming: gravity
                    ? AimPoint(e).DirectionTo(z.Point) : Vector2.Up, ability: z.Attack.Id);
            }
        }
    }

    public void SpreadSpores(EnemyBase dead)
    {
        if (dead.Infected <= 0) return;
        foreach (var other in Nearby(80, dead.GlobalPosition))
        {
            other.AcidPower = dead.AcidPower;
            other.AcidSource = "spore_bloom";
            other.Corrode(4);
            ShowAttack("spore_bloom", AimPoint(dead), AimPoint(other), relayed: true);
        }
    }

    private void Attack(SubmoduleActive a, float normal, bool held, float factor = 1, string? source = null)
    {
        float p = normal * factor;
        var mineral = a.Mineral;
        float damage = p * (held && a.Mode == DuringMode.Pulse ? 1.6f : 2);
        float reach = _castingUltimate ? SubmoduleCatalog.UltimateReach : 1;
        float radius = Stats.BurstRadius(reach);
        void Hit(EnemyBase e, float multiplier = 1, Vector2? origin = null)
        {
            HitMob(e, damage * multiplier, mineral, incoming: origin?.DirectionTo(AimPoint(e)), ability: source ?? a.Id);
        }
        switch (a.Target(held))
        {
            case AttackTarget.Burst:
                ShowAttack(a.Id, RiderCenter, RiderCenter, radius, .43f);
                bool practiceShatter = PracticeFeedback && !_castingUltimate && a.Id == "shatter" && HasActiveTrick();
                if (practiceShatter && _shatter == ShatterOutcome.None) _shatter = ShatterOutcome.Missed;
                foreach (var e in Nearby(radius))
                {
                    if (a.Id == "shatter" && e.SlowRemaining <= 0)
                    {
                        Chill(e,2 * factor * (1 + Stats["chill_duration"]));
                        if (practiceShatter && _shatter != ShatterOutcome.Detonated) _shatter = ShatterOutcome.Chilled;
                        continue;
                    }
                    if (a.Id == "frost_nova") Chill(e,2 * (1 + Stats["chill_duration"]));
                    Hit(e, a.Id == "shatter" ? 2 : a.Id == "void_rupture" ? 2 - _life / _capacity : 1);
                    if (a.Id == "shatter") e.Thaw();
                    if (practiceShatter) _shatter = ShatterOutcome.Detonated;
                }
                return;
            case AttackTarget.Contact:
                if (!held) { Store("discharge", p); return; }
                foreach (var e in Nearby(SubmoduleCatalog.ContactRange))
                    if (_affected.Add(e.GetInstanceId()))
                    {
                        CountDuringAttack();
                        ShowAttack(a.Id, RiderCenter, AimPoint(e), 32);
                        Hit(e, a.Id == "void_rupture" ? 2 - _life / _capacity : 1);
                    }
                return;
            case AttackTarget.Orbit:
                float orbit = SubmoduleCatalog.OrbitRadius * reach;
                ShowAttack(a.Id, RiderCenter, RiderCenter, orbit, .51f, follow: true);
                foreach (var e in Nearby(orbit)) Hit(e, .6f);
                return;
            case AttackTarget.Trail: case AttackTarget.Ahead: case AttackTarget.Ranged when a.Id == "gravity_well":
                bool well = a.Id == "gravity_well";
                var center = well ? held ? GlobalPosition + Vector2.Right * GetVisualTravelDirection() * SubmoduleCatalog.WellOffset
                    : Aim()?.GlobalPosition : GlobalPosition;
                if (center == null)
                {
                    ShowAttack(a.Id, RiderCenter, RiderCenter, miss: true);
                    return;
                }
                float life = held ? .38f : well ? 1 : 2;
                float zoneRadius = (well ? SubmoduleCatalog.WellRadius : SubmoduleCatalog.WakeRadius) * reach;
                ShowAttack(a.Id, RiderCenter, center.Value, zoneRadius, life);
                if (!well) WakeSplash(center.Value);
                _zones.Add(new Zone { Point = center.Value, Attack = a, Strength = p * (held ? .55f : 1),
                    Pull = normal * (held ? .55f : 1), Radius = zoneRadius, Until = _clock + life, Next = _clock });
                return;
        }
        var target = a.Id switch
        {
            "spore_bloom" when held => Aim(eligible: e => e.Infected <= 0),
            "judgment_mark" when held => Aim(eligible: e => e.Judgment == 0),
            _ => Aim(wounded: a.Id == "executioner")
        };
        if (target == null)
        {
            ShowAttack(a.Id, RiderCenter, RiderCenter + Vector2.Right * GetVisualTravelDirection() * 43, miss: true);
            return;
        }
        Vector2 origin = target.GlobalPosition;
        switch (a.Id)
        {
            case "flamethrower": case "halo_blades": case "ice_lance": case "prism_beam":
                bool narrow = a.Id is "ice_lance" or "prism_beam";
                Vector2 direction = GlobalPosition.DirectionTo(AimPoint(target));
                if (direction == Vector2.Zero) direction = Vector2.Right * GetVisualTravelDirection();
                float length = GlobalPosition.DistanceTo(AimPoint(target));
                if (!held && a.Id == "flamethrower") { Store("flame", p, .4f); _flameTick = _clock + .15f; }
                foreach (var e in Nearby(Stats.TargetRange))
                {
                    Vector2 offset = AimPoint(e) - GlobalPosition;
                    if (offset.Dot(direction) < 0 || Mathf.Abs(offset.Cross(direction)) > reach * (narrow ? 14 : 15 + offset.Length() * .38f)) continue;
                    if (e != target && !VisibleTarget(e)) continue;
                    length = Mathf.Max(length, offset.Dot(direction));
                    Hit(e, held && a.Mode == DuringMode.Continuous ? .5f : a.Id == "flamethrower" ? .5f : 1);
                }
                ShowAttack(a.Id, RiderCenter, GlobalPosition + direction * (length + (narrow ? 14 : 0)), life: .24f,
                    follow: a.Mode == DuringMode.Continuous && (held || a.Id == "flamethrower"),
                    target: target, held: held);
                break;
            case "cinder_mortar":
                var impact = origin + target.Velocity.LimitLength(200) * .14f;
                ShowAttack(a.Id, RiderCenter, impact, radius * .65f, .42f);
                _impactSounds.Add((_clock + .25f, impact.X, true));
                foreach (var e in Nearby(radius * .65f, impact)) Hit(e, origin: impact);
                break;
            case "acid_spit": case "spore_bloom":
                if (a.Id == "spore_bloom")
                {
                    target.Infected = 3;
                }
                target.AcidPower = .55f * p;
                target.AcidSource = a.Id;
                target.Corrode(9, 1f / 3);
                ShowAttack(a.Id, RiderCenter, AimPoint(target), life: .36f);
                Hit(target, .5f);
                break;
            case "chain_lightning":
                ShowAttack(a.Id, RiderCenter, AimPoint(target));
                Hit(target);
                foreach (var e in Nearby(105 * reach, origin).Where(e => e != target).Take(_castingUltimate ? 5 : held ? 1 : 2))
                {
                    ShowAttack(a.Id, AimPoint(target), AimPoint(e), relayed: true);
                    Hit(e, .8f, AimPoint(target));
                }
                break;
            case "velocity_cannon":
                ShowAttack(a.Id, RiderCenter, AimPoint(target));
                Hit(target, .6f + Mathf.Min(2, Velocity.Length() / MoveSpeed));
                break;
            case "judgment_mark":
                target.Marked = Mathf.Max(target.Marked, 3 * (1 + Stats["mark_duration"]));
                target.Judgment = 3 * p;
                ShowAttack(a.Id, RiderCenter, AimPoint(target), life: .48f, target: target);
                break;
            case "executioner":
                ShowAttack(a.Id, RiderCenter, AimPoint(target), life: .36f);
                Hit(target, target.CurrentHealth < .3f * target.MaxHealth ? 2 : 1);
                break;
        }
    }

    private bool Shielded => _shield + _normal.Shield + _ultimate.Shield > 0 || Buff("mirror_coil") > 0 ||
        Buff("kiln_plating") > 0 || Buff("backdraft") > 0 || Buff("ice_aegis") > 0;

    // Only stop the visible round at a shield that can respond to it. A held
    // guard may be recharging, and sustained plating only covers contact.
    private bool ReadyGuard(string id) => Timed(id)>0 || Sustained(id)>0 && Cooldown(id)<=0;
    internal bool GuardsRounds => Evading || OverclockImmune || LegacyArmor>0 || Barrier>0 ||
        Timed("kiln_plating")>0 || ReadyGuard("mirror_coil") || ReadyGuard("backdraft") ||
        ReadyGuard("ice_aegis") || ReadyGuard("capacitor_guard");
    internal bool ShowShield => GuardsRounds || Sustained("kiln_plating")>0;

    private void Protection(string id, float normal, bool held, float dt, SocketBonus bonus)
    {
        float p = normal * bonus.Factor;
        float capacity = _capacity * (held && id == "adaptive_shell" ? normal : p) * (1 + Stats["shield_capacity"]);
        switch (id)
        {
            case "repair_nanites":
                if (held) _held["regen"] = Velocity.Length() > 1 ? .03f * p : 0;
                else { Store("regen", .04f * p, 2); StartCooldown(id, 5); }
                break;
            case "adaptive_shell": case "hardlight_shield":
                bool hard = id == "hardlight_shield";
                if (!held)
                {
                    _shield = Mathf.Max(_shield, capacity * (hard ? .2f : .12f));
                    Store("barrier", 1, hard ? 2 : 3);
                }
                else if (!hard) Running.Shield = Mathf.Min(capacity * .2f,
                    Running.Shield + capacity * .05f * dt * (1 + Stats["shield_recharge"]) * bonus.Factor);
                else if (Cooldown(id) <= 0) Running.Shield = capacity * .15f;
                break;
            case "heat_screen":
                if (held && Cooldown(id) > 0) return;
                foreach (var node in GetTree().GetNodesInGroup("hostile_bullets"))
                    if (node is BulletProjectile b && !b.IsQueuedForDeletion() && GlobalPosition.DistanceTo(b.GlobalPosition) < (held ? 45 : 80) * p)
                    {
                        Intercepted?.Invoke(b.GlobalPosition, b.TravelDirection);
                        b.QueueFree();
                        if (held) { StartCooldown(id, Running.Item.Active.IntervalSeconds); break; }
                    }
                break;
            case "cold_snap":
                foreach (var e in Nearby(80 * normal))
                    if (held) e.WindupSlow = Mathf.Max(e.WindupSlow, Mathf.Min(.85f, .35f * p));
                    else if (e is RaiderEnemy) e.Distract(.6f * p * (1 + Stats["chill_duration"]));
                break;
            case "dread_field":
                foreach (var e in Nearby(80))
                {
                    e.Dread = (held ? .05f : 2) * (1 + Stats["curse_duration"]);
                    e.DreadStrength = (held ? .2f : .3f) * p;
                }
                break;
            case "sanctuary":
                if (held) _held[id] = .2f * p;
                else { _sanctuary = GlobalPosition; Store("field", .4f * p, 2); }
                break;
            case "siphon_veil":
                if (held) _held["leech"] = .08f * p;
                else Store("siphon", .2f * p);
                break;
            case "flash_step":
                if (held) _held[id] = .25f * p;
                else _evade = Mathf.Max(_evade, .2f * p);
                break;
            case "purge":
                Consume("shock_slow");
                if (held) _held[id] = p;
                else if (bonus.Percent > 0) Store(id, 1, bonus.Grace(_sequence.Power));
                break;
            case "capacitor_guard":
                if (held) _held[id] = normal;
                else Store(id, bonus.Factor);
                break;
            case "mirror_coil" when held:
                _held[id] = normal; // Only the reflection scales, not the blocked amount.
                break;
            case "softfall" when !held:
                Store(id, bonus.Factor);
                break;
            case "safety_net":
                if (held) _held[id] = p;
                else Store(id, p, 1.5f * p);
                break;
            default:
                if (held) _held[id] = p;
                else Store(id, p, id == "phase_skin" ? .4f * p : 1.5f);
                break;
        }
    }

    private float Defend(float raw, EnemyBase source, bool bullet, bool hazard, bool contact,
        float passive, out MineralType? guard)
    {
        guard = null;
        if (contact && Buff("phase_skin") > 0)
        {
            guard = MineralType.Umbra;
            return 0;
        }
        float dodge = Stats["dodge"] + (Velocity.Length() > MoveSpeed ? Buff("flash_step") : 0);
        if (!hazard && dodge > 0 && GD.Randf() < Mathf.Min(.35f, dodge))
        {
            guard = MineralType.Solar;
            return 0;
        }
        float damage = raw;
        if (source?.Dread > 0)
        {
            damage *= Mathf.Max(.2f, 1 - source.DreadStrength);
            guard = MineralType.Umbra;
        }
        foreach (string id in ProtectionOrder)
        {
            if (!ReadyGuard(id) || id == "ice_aegis" && !bullet || id == "mirror_coil" && hazard) continue;
            bool once = Timed(id) > 0;
            float p = once ? Consume(id) : Buff(id);
            var owner = _ultimate.Held.GetValueOrDefault(id) > _normal.Held.GetValueOrDefault(id) ? _ultimate : _normal;
            float factor = owner == _normal ? _bonuses.During.Factor : 1;
            if (!once && id != "capacitor_guard") StartCooldown(id, owner.Item.Active.IntervalSeconds);
            float blocked = once || id is "ice_aegis" or "backdraft" ? damage :
                Mathf.Min(damage, id == "capacitor_guard" ? damage * .25f * p : 2 * p);
            damage -= blocked;
            if (blocked > 0)
            {
                guard = SubmoduleCatalog.Active(id).Mineral;
                ShowAttack(id, RiderCenter, RiderCenter, life: .3f, follow: true, activation: true,
                    target: id is "mirror_coil" or "ice_aegis" ? source : null);
            }
            if (id == "capacitor_guard")
            {
                float gain = once ? blocked * .03f * p : Mathf.Min(.1f - owner.Earned, blocked * .03f * factor);
                ChargeUltimate(gain);
                if (!once) owner.Earned += gain;
            }
            if (id == "ice_aegis" && source != null)
            {
                if (once) source.Distract(.5f * p);
                Chill(source,p * (1 + Stats["chill_duration"]));
            }
            if (id == "mirror_coil" && source != null)
            {
                float reflected = blocked / _hitScale * p * (once ? 1 : factor) * (1 + Stats["reflection_damage"]);
                Callable.From(() => { if (IsInstanceValid(source)) HitMob(source, reflected, MineralType.Solar, ability: id); }).CallDeferred();
            }
            if (id == "backdraft")
                Callable.From(() => Attack(SubmoduleCatalog.Active("blast_furnace"), p, false, source: id)).CallDeferred();
            if (damage <= 0) return 0;
        }
        damage *= passive;
        float field = Buff("sanctuary") + (GlobalPosition.DistanceTo(_sanctuary) < 80 ? Buff("field") : 0);
        float plating = .6f * Consume("kiln_plating") + (contact ? .35f * Sustained("kiln_plating") : 0);
        float cushion = Velocity.Y > 0 && (contact || hazard) ? .25f * Sustained("softfall") : 0;
        if (plating > 0) guard = MineralType.Cinder;
        else if (field > 0) guard = MineralType.Lumen;
        else if (cushion > 0) guard = MineralType.Azure;
        damage *= Mathf.Max(.1f, 1 - (field + plating + cushion));
        if (Barrier > 0) guard = null; // The outer HP shield takes the remaining hit in cyan.
        void Absorb(Channel c)
        {
            float absorbed = Mathf.Min(damage, c.Shield);
            if (absorbed > 0 && c.Item?.ActiveId == "hardlight_shield")
                StartCooldown("hardlight_shield", c.Item.Active.IntervalSeconds);
            c.Shield -= absorbed;
            damage -= absorbed;
        }
        Absorb(_ultimate);
        Absorb(_normal);
        float use = Mathf.Min(damage, _shield);
        _shield -= use;
        return damage - use;
    }
    private static readonly string[] ProtectionOrder = { "ice_aegis", "mirror_coil", "backdraft", "capacitor_guard" };
}
