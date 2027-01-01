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

    private bool VisibleTarget(EnemyBase enemy) => ClearShot(GlobalPosition + Vector2.Up * 12, enemy);

    private bool ClearShot(Vector2 from, EnemyBase enemy)
    {
        using var ray = PhysicsRayQueryParameters2D.Create(from, AimPoint(enemy), 1);
        using var result = GetWorld2D().DirectSpaceState.IntersectRay(ray);
        return result.Count == 0;
    }

    // Both bonuses require strictly less than 30%, even at 60 / 200 HP.
    private static bool InExecutionRange(EnemyBase e) => 10L * e.CurrentHealth < 3L * e.MaxHealth;

    private float ScaleHit(EnemyBase e, float damage, float sourceBonus, bool periodic, out bool critical)
    {
        float bonus = Stats["all_damage"] + sourceBonus;
        if (periodic) bonus += Stats["damage_over_time"];
        else
        {
            float distance = GlobalPosition.DistanceSquaredTo(e.GlobalPosition);
            if (distance <= 80 * 80) bonus += Stats["close_damage"];
            if (distance >= 200 * 200) bonus += Stats["distant_damage"];
            if (IsGrinding) bonus += Stats["grinding_damage"];
            else if (!IsOnFloor()) bonus += Stats["airborne_damage"];
            if (Stats["group_damage"] > 0 || Stats["isolated_damage"] > 0)
                bonus += Stats[Nearby(80, e.GlobalPosition).Any(other => other != e) ? "group_damage" : "isolated_damage"];
        }
        if (e.SlowRemaining > 0) bonus += Stats["chilled_damage"];
        if (e.AcidTicks > 0) bonus += Stats["corroded_damage"];
        if (e.AirTarget) bonus += Stats["air_target_damage"];
        if (InExecutionRange(e)) bonus += Stats["execution_damage"];
        if (_life * 2 < _capacity) bonus += Stats["low_life_damage"];
        if (Velocity.Length() > MoveSpeed) bonus += Stats["high_speed_damage"];
        if (Shielded) bonus += Stats["shielded_damage"];
        if (e.Marked > 0) bonus += Stats["marked_damage"];
        if (e.Curse > 0) bonus += e.CurseStrength;
        critical = Stats["critical_chance"] > 0 && GD.Randf() < Stats["critical_chance"];
        if (critical)
            damage *= 1.5f + Stats["critical_damage"];
        float hit = damage * (1 + bonus);
        if (PracticeFeedback && _firstHit == 0) _firstHit = hit * _attackScale;
        return hit;
    }

    private sealed class Zone
    {
        public Vector2 Point;
        public float Next, Damage, Radius, Pull;
        public int Ticks;
        public SubmoduleActive Attack;
        public ModuleType Family;
    }
    private readonly List<Zone> _zones = new();
    private void TickZones()
    {
        for (int i = _zones.Count - 1; i >= 0; i--)
        {
            var z = _zones[i];
            if (_clock < z.Next) continue;
            z.Next += .2f;
            if (--z.Ticks == 0) _zones.RemoveAt(i);
            bool gravity = z.Attack.Id == "gravity_well";
            if (z.Attack.Id == "cinder_mortar") _sounds?.MortarImpact(z.Point.X - GlobalPosition.X);
            foreach (var e in Nearby(z.Radius, z.Point))
            {
                if (gravity && e.CanProcess() && e.KnockbackResistance < 1)
                    e.MoveAndCollide((z.Point - e.GlobalPosition).LimitLength(12 * z.Pull * (1 - e.KnockbackResistance)));
                HitMob(e, z.Damage, z.Attack.Mineral, periodic: gravity, incoming: gravity
                    ? AimPoint(e).DirectionTo(z.Point) : z.Point.DirectionTo(AimPoint(e)), ability: z.Attack.Id, family: z.Family);
            }
        }
    }

    public void SpreadSpores(EnemyBase dead)
    {
        if (dead.Infected <= 0) return;
        foreach (var other in Nearby(105, dead.GlobalPosition))
        {
            other.ApplyCorrosion("spore_bloom", .3f * dead.SporePower, 6, family:dead.SporeFamily);
            ShowAttack("spore_bloom", AimPoint(dead), AimPoint(other), relayed: true);
        }
    }

    private void Attack(ModuleType family, SubmoduleActive a, float normal, bool held, float factor = 1, string? source = null)
    {
        float p = normal * factor;
        var mineral = a.Mineral;
        // Base hits are in socket units (10 campaign HP before upgrades).
        // Continuous and distance attacks have their own per-tick budgets.
        float strike = p * (held && a.Mode == DuringMode.Pulse ? a.PulseStrength(family) : 1);
        float reach = _castingUltimate ? SubmoduleCatalog.UltimateReach : 1;
        float radius = Stats.BurstRadius(reach * a.BurstScale);
        float missingHull = 1 - _life / _capacity;
        void Hit(EnemyBase e, float amount, Vector2? origin = null)
        {
            HitMob(e, strike * amount, mineral, incoming: origin?.DirectionTo(AimPoint(e)), ability: source ?? a.Id, family:family);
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
                    Hit(e, a.Id switch
                    {
                        "blast_furnace" when source == null => GlobalPosition.DistanceTo(e.GlobalPosition) <= radius * .5f
                            ? 3.3f : 2.2f,
                        "shatter" => 5.4f,
                        "void_rupture" => 2 + 3.2f * missingHull,
                        _ => 2
                    });
                    if (a.Id == "shatter") e.Thaw();
                    if (practiceShatter) _shatter = ShatterOutcome.Detonated;
                }
                return;
            case AttackTarget.Contact:
                if (!held) { Store("discharge", p, family:family); return; }
                foreach (var e in Nearby(SubmoduleCatalog.ContactRange))
                    if (_affected.Add(e.GetInstanceId()))
                    {
                        CountDuringAttack();
                        ShowAttack(a.Id, RiderCenter, AimPoint(e), 32);
                        Hit(e, a.Id == "void_rupture" ? 2.4f + 3.2f * missingHull : 2.8f);
                    }
                return;
            case AttackTarget.Orbit:
                float orbit = SubmoduleCatalog.OrbitRadius * reach;
                // Small cuts reward staying in orbit. A single pass favors a burst or contact hit.
                ShowAttack(a.Id, RiderCenter, RiderCenter, orbit, .24f, follow: true, held: true);
                foreach (var e in Nearby(orbit)) Hit(e, .6f);
                return;
            case AttackTarget.Trail:
                StartCausticWake(p, reach, held, family);
                return;
            case AttackTarget.Ahead: case AttackTarget.Ranged when a.Id == "gravity_well":
                var center = held ? GlobalPosition + Vector2.Right * GetVisualTravelDirection() * SubmoduleCatalog.WellOffset
                    : Aim()?.GlobalPosition;
                if (center == null)
                {
                    ShowAttack(a.Id, RiderCenter, RiderCenter, miss: true);
                    return;
                }
                float zoneRadius = SubmoduleCatalog.WellRadius * reach;
                ShowAttack(a.Id, RiderCenter, center.Value, zoneRadius, held ? .19f : 1);
                _zones.Add(new Zone { Point = center.Value, Attack = a, Damage = .5f * p, Ticks = held ? 1 : 5,
                    Pull = normal * (held ? .75f : 1), Radius = zoneRadius, Next = _clock, Family = family });
                return;
        }
        if (a.Id == "flamethrower" && !held)
        {
            Store("flame", p, .4f, family);
            _flameTick = _clock + a.TickSeconds;
        }
        bool charging = held && a.HoldPulses(family);
        bool ChargedHere(EnemyBase enemy) => charging && _affected.Contains(enemy.GetInstanceId());
        var target = a.Id switch
        {
            "spore_bloom" when held => Aim(eligible: e => e.Infected <= 0 || e.SporeFamily == family && ChargedHere(e)) ?? Aim(),
            "judgment_mark" when held => Aim(eligible: e => e.Judgment == 0) ??
                (charging ? Aim(eligible: e => e.JudgmentFamily == family && ChargedHere(e)) : null),
            _ => Aim(wounded: a.Id == "executioner", rangeScale: a.AimScale)
        };
        if (target == null)
        {
            ShowAttack(a.Id, RiderCenter, RiderCenter + Vector2.Right * GetVisualTravelDirection() * 43, miss: true);
            return;
        }
        // A mark or infection can pay out only once. Combine pulses of this same
        // hold on that target, up to one Start-strength payload, with no extra detonations.
        float Payload(float previous, float amount)
        {
            if (!ChargedHere(target)) return amount * strike;
            return Mathf.Min(previous + amount * strike, amount * Output(family, Running.Item) * factor);
        }
        switch (a.Id)
        {
            case "flamethrower": case "ice_lance": case "prism_beam":
                bool flame = a.Id == "flamethrower";
                Vector2 direction = GlobalPosition.DirectionTo(AimPoint(target));
                if (direction == Vector2.Zero) direction = Vector2.Right * GetVisualTravelDirection();
                float length = GlobalPosition.DistanceTo(AimPoint(target));
                foreach (var e in Nearby(Stats.TargetRange * a.AimScale))
                {
                    Vector2 offset = AimPoint(e) - GlobalPosition;
                    float forward = offset.Dot(direction);
                    float width = flame ? 12 + forward * .22f : a.Id == "ice_lance" ? 11 : 17;
                    if (forward < 0 || Mathf.Abs(offset.Cross(direction)) > reach * width) continue;
                    if (e != target && !VisibleTarget(e)) continue;
                    length = Mathf.Max(length, forward);
                    Hit(e, a.Id switch
                    {
                        "ice_lance" => e == target ? SubmoduleCatalog.LanceDamage : 1,
                        "prism_beam" => held ? .45f : 1.8f,
                        _ => (held ? .55f : 1.5f) * (1 - .5f * Mathf.SmoothStep(120, 280, offset.Length()))
                    });
                }
                ShowAttack(a.Id, RiderCenter, GlobalPosition + direction * (length + (flame ? 0 : 14)), life: .24f,
                    follow: a.Mode == DuringMode.Continuous && (held || flame),
                    target: target, held: held);
                break;
            case "halo_blades":
                // One blade per enemy in the fan. The side blades can split up
                // across a flock, but never triple-hit the central target.
                Vector2 axis = GlobalPosition.DirectionTo(AimPoint(target));
                if (axis == Vector2.Zero) axis = Vector2.Right * GetVisualTravelDirection();
                foreach (var e in Nearby(Stats.TargetRange).Where(e => e == target ||
                    GlobalPosition.DirectionTo(AimPoint(e)).Dot(axis) >= .8f && VisibleTarget(e))
                    .OrderBy(e => e == target ? -1 : GlobalPosition.DistanceSquaredTo(e.GlobalPosition)).Take(3))
                {
                    ShowAttack(a.Id, RiderCenter, AimPoint(e));
                    Hit(e, e.AirTarget ? 2.1f : 1.25f);
                }
                break;
            case "cinder_mortar":
                var impact = target.GlobalPosition + target.Velocity.LimitLength(200) * SubmoduleCatalog.MortarFlight;
                ShowAttack(a.Id, RiderCenter, impact, radius * .8f, SubmoduleCatalog.MortarLifetime);
                _zones.Add(new Zone { Point = impact, Attack = a, Radius = radius * .8f, Damage = strike * 2.25f,
                    Next = _clock + SubmoduleCatalog.MortarFlight, Ticks = 1, Family = family });
                break;
            case "acid_spit":
                target.ApplyCorrosion(a.Id, .3f * strike, 9, family:family);
                ShowAttack(a.Id, RiderCenter, AimPoint(target), life: .36f);
                Hit(target, 1);
                break;
            case "spore_bloom":
                float spores = Payload(target.Infected > 0 && target.SporeFamily == family ? target.SporePower : 0, 1);
                if (target.Infected <= 0 || spores >= target.SporePower)
                {
                    target.Infected = 3;
                    target.SporePower = spores;
                    target.SporeFamily = family;
                    if (charging) _affected.Add(target.GetInstanceId());
                }
                ShowAttack(a.Id, RiderCenter, AimPoint(target), life: .36f);
                Hit(target, 1.8f);
                break;
            case "chain_lightning":
                var struck = new HashSet<EnemyBase>();
                var from = RiderCenter;
                int hops = _castingUltimate ? 5 : 2;
                float shock = 1.5f;
                for (int i = 0; i <= hops && target != null; i++)
                {
                    var point = AimPoint(target);
                    ShowAttack(a.Id, from, point, relayed: i > 0);
                    Hit(target, shock, from);
                    if (i == hops) break;
                    struck.Add(target);
                    from = point;
                    shock *= .75f;
                    target = Nearby(105 * reach, target.GlobalPosition).Where(e => !struck.Contains(e))
                        .OrderBy(e => from.DistanceSquaredTo(AimPoint(e))).FirstOrDefault(e => ClearShot(from, e));
                }
                break;
            case "velocity_cannon":
                ShowAttack(a.Id, RiderCenter, AimPoint(target));
                float travel = Mathf.Abs(IsGrinding ? _railSpeed : Velocity.X);
                // During already fires more often at speed. Give each of its
                // bolts a shallower speed bonus than a single charged shot.
                float speed = Mathf.Min(1.6f, travel / MoveSpeed);
                Hit(target, held ? .8f + .4f * speed : 1 + 1.5f * speed);
                break;
            case "judgment_mark":
                target.ApplyJudgment(Payload(target.Judgment,3.5f), 3 * (1 + Stats["mark_duration"]), family);
                if (charging) _affected.Add(target.GetInstanceId());
                ShowAttack(a.Id, RiderCenter, AimPoint(target), life: .48f, target: target);
                break;
            case "executioner":
                ShowAttack(a.Id, RiderCenter, AimPoint(target), life: .36f);
                Hit(target, InExecutionRange(target) ? 4.5f : 1.8f);
                break;
        }
    }

    private bool Shielded => PrismReady || _shield + _normal.Shield + _ultimate.Shield > 0 || Buff("mirror_coil") > 0 ||
        Buff("kiln_plating") > 0 || Buff("backdraft") > 0 || Buff("ice_aegis") > 0;

    // Only stop the visible round at a shield that can respond to it. A held
    // guard may be recharging, and sustained plating only covers contact.
    private bool ReadyGuard(string id) => Timed(id)>0 || Sustained(id)>0 && Cooldown(id)<=0;
    internal bool GuardsRounds => PrismReady || Evading || OverclockImmune || LegacyArmor>0 || Barrier>0 ||
        Timed("kiln_plating")>0 || ReadyGuard("mirror_coil") || ReadyGuard("backdraft") ||
        ReadyGuard("ice_aegis") || ReadyGuard("capacitor_guard");
    internal bool ShowShield => GuardsRounds || Sustained("kiln_plating")>0;

    private void Protection(ModuleType family, string id, float normal, bool held, float dt, SocketBonus bonus)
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
                    Store("barrier", 1, (hard ? 2 : 3) * (1 + Stats["shield_duration"]));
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
                else StartEvade(.2f * p);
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
                else Store(id, p, id == "phase_skin" ? .4f * p : 1.5f, family);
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
        // Spend the line's prism before consuming a socket or draining a barrier.
        if (PrismReady && bullet && !hazard && !OverclockImmune && raw>0)
        {
            _prismSeconds = 0;
            guard = MineralType.Lumen;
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
            var family = once ? _storedFamily.GetValueOrDefault(id) : owner.Host;
            float factor = owner == _normal ? LiveBonus(TrickTrigger.During).Factor : 1;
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
                Callable.From(() => { if (IsInstanceValid(source)) HitMob(source, reflected, MineralType.Solar, ability: id, family:family); }).CallDeferred();
            }
            if (id == "backdraft")
                Callable.From(() => Attack(family, SubmoduleCatalog.Active("blast_furnace"), p, false, source: id)).CallDeferred();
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
