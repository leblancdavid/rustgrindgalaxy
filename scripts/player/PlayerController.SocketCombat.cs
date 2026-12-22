using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class PlayerController
{
    public readonly record struct AttackCue(string Id, Vector2 From, Vector2 To, float Radius,
        float Lifetime, Color Tint, bool Ultimate, bool Follow, bool Miss);
    public event System.Action<AttackCue> AttackShown;

    // Raider origins sit at the floor. Aim at the center of the hurt area instead.
    private static Vector2 AimPoint(EnemyBase e) => e.GlobalPosition + (e is RaiderEnemy ? Vector2.Up * 16 : Vector2.Zero);

    private void ShowAttack(string id, Vector2 from, Vector2 to, float radius = 0, float life = .28f,
        bool follow = false, bool miss = false, Color tint = default)
    {
        AttackShown?.Invoke(new(id, from, to, radius, life, tint, _castingUltimate, follow, miss));
    }

    private IEnumerable<EnemyBase> Nearby(float range, Vector2? origin = null)
    {
        var center = origin ?? GlobalPosition;
        foreach (var node in GetTree().GetNodesInGroup("mobs"))
            if (node is EnemyBase e && e.CurrentHealth > 0 && !e.IsQueuedForDeletion()
                && center.DistanceSquaredTo(e.GlobalPosition) <= range * range) yield return e;
    }

    private EnemyBase Aim(bool ahead = false, bool wounded = false)
    {
        var candidates = Nearby(240 * (1 + Stats["target_range"]))
            .Where(e => !ahead || (e.GlobalPosition.X - GlobalPosition.X) * GetVisualTravelDirection() > 0)
            .OrderBy(e => wounded ? (float)e.CurrentHealth / e.MaxHealth : e == _lock && Buff("lock") > 0 ? -1 : 0)
            .ThenBy(e => GlobalPosition.DistanceSquaredTo(e.GlobalPosition));
        foreach (var e in candidates)
        {
            using var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition, AimPoint(e), 1);
            using var result = GetWorld2D().DirectSpaceState.IntersectRay(ray);
            if (result.Count == 0) return e;
        }
        return null;
    }

    private float ScaleHit(EnemyBase e, float damage, MineralType? mineral, bool periodic)
    {
        float bonus = Stats["all_damage"];
        if (mineral.HasValue) bonus += Stats[mineral.Value.ToString().ToLowerInvariant() + "_damage"];
        if (periodic) bonus += Stats["damage_over_time"];
        if (e.SlowRemaining > 0) bonus += Stats["chilled_damage"];
        if (e.AcidTicks > 0) bonus += Stats["corroded_damage"];
        if (e.AirTarget) bonus += Stats["air_target_damage"];
        if (e.CurrentHealth < .3f * e.MaxHealth) bonus += Stats["execution_damage"];
        if (CurrentHealth * 2 < MaxHealth) bonus += Stats["low_life_damage"];
        if (Velocity.Length() > MoveSpeed) bonus += Stats["high_speed_damage"];
        if (Shielded) bonus += Stats["shielded_damage"];
        if (e.Marked > 0) bonus += Stats["marked_damage"];
        if (e.Curse > 0) bonus += e.CurseStrength;
        if (Stats["critical_chance"] > 0 && GD.Randf() < Stats["critical_chance"])
            damage *= 1.5f + Stats["critical_damage"];
        float extra = e.Judgment * (1 + Stats["lumen_damage"] + Stats["all_damage"]);
        e.Judgment = 0;
        return damage * (1 + bonus) + extra;
    }

    private sealed class Zone
    {
        public Vector2 Point;
        public float Until, Next, Strength;
        public MineralType Mineral;
    }
    private readonly List<Zone> _zones = new();
    private void TickZones()
    {
        for (int i = _zones.Count - 1; i >= 0; i--)
        {
            var z = _zones[i];
            if (z.Until <= _clock) { _zones.RemoveAt(i); continue; }
            if (_clock < z.Next) continue;
            z.Next += .2f;
            bool gravity = z.Mineral == MineralType.Umbra;
            float radius = gravity ? 72 : 34;
            foreach (var e in Nearby(radius, z.Point))
            {
                if (gravity && e.CanProcess()) e.MoveAndCollide((z.Point - e.GlobalPosition).LimitLength(12 * z.Strength));
                HitMob(e, .55f * z.Strength, z.Mineral, true);
            }
        }
    }

    public void SpreadSpores(EnemyBase dead)
    {
        if (dead.Infected <= 0) return;
        foreach (var other in Nearby(80, dead.GlobalPosition))
        {
            other.AcidPower = dead.AcidPower;
            other.Corrode(4);
            ShowAttack("spore_bloom", AimPoint(dead), AimPoint(other));
        }
    }

    private void Attack(SubmoduleActive a, float p, bool held)
    {
        var mineral = a.Mineral;
        float damage = p * (held && a.Mode == DuringMode.Pulse ? 1.6f : 2);
        float reach = _castingUltimate ? 1.8f : 1;
        float radius = 80 * reach * (1 + Stats["explosion_radius"]);
        void Hit(EnemyBase e, float multiplier = 1)
        {
            HitMob(e, damage * multiplier, mineral);
        }
        switch (a.Id)
        {
            case "blast_furnace": case "frost_nova": case "shatter": case "void_rupture" when !held:
                ShowAttack(a.Id, GlobalPosition, GlobalPosition, radius, .43f);
                foreach (var e in Nearby(radius))
                {
                    if (a.Id == "shatter" && e.SlowRemaining <= 0) { e.Chill(2 * (1 + Stats["chill_duration"])); continue; }
                    if (a.Id == "frost_nova") e.Chill(2 * (1 + Stats["chill_duration"]));
                    Hit(e, a.Id == "shatter" ? 2 : a.Id == "void_rupture" ? 2 - (float)CurrentHealth / MaxHealth : 1);
                    if (a.Id == "shatter") e.Thaw();
                }
                return;
            case "static_discharge": case "void_rupture":
                if (!held) { Store("discharge", p); return; }
                foreach (var e in Nearby(30))
                    if (_affected.Add(e.GetInstanceId()))
                    {
                        ShowAttack(a.Id, GlobalPosition, AimPoint(e), 32);
                        Hit(e, a.Id == "void_rupture" ? 2 - (float)CurrentHealth / MaxHealth : 1);
                    }
                return;
            case "halo_blades" when held:
                ShowAttack(a.Id, GlobalPosition, GlobalPosition, 46 * reach, .51f, follow: true);
                foreach (var e in Nearby(46 * reach)) Hit(e, .6f);
                return;
            case "caustic_wake": case "gravity_well":
                bool well = a.Id == "gravity_well";
                var center = well ? held ? GlobalPosition + Vector2.Right * GetVisualTravelDirection() * 45 : Aim()?.GlobalPosition : GlobalPosition;
                if (center == null)
                {
                    ShowAttack(a.Id, GlobalPosition, GlobalPosition, miss: true);
                    return;
                }
                float life = held ? .38f : well ? 1 : 2;
                ShowAttack(a.Id, GlobalPosition, center.Value, well ? 72 : 34, life);
                _zones.Add(new Zone { Point = center.Value, Mineral = mineral, Strength = p * (held ? .55f : 1),
                    Until = _clock + life, Next = _clock });
                return;
        }
        var target = Aim(wounded: a.Id == "executioner");
        if (target == null)
        {
            ShowAttack(a.Id, GlobalPosition, GlobalPosition + Vector2.Right * GetVisualTravelDirection() * 43, miss: true);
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
                foreach (var e in Nearby(240 * (1 + Stats["target_range"])))
                {
                    Vector2 offset = AimPoint(e) - GlobalPosition;
                    if (offset.Dot(direction) < 0 || Mathf.Abs(offset.Cross(direction)) > reach * (narrow ? 14 : 15 + offset.Length() * .38f)) continue;
                    length = Mathf.Max(length, offset.Dot(direction));
                    Hit(e, held && a.Mode == DuringMode.Continuous ? .5f : a.Id == "flamethrower" ? .5f : 1);
                }
                ShowAttack(a.Id, GlobalPosition, GlobalPosition + direction * (length + (narrow ? 14 : 0)), life: .24f,
                    follow: held && a.Mode == DuringMode.Continuous);
                break;
            case "cinder_mortar":
                var impact = origin + target.Velocity.LimitLength(200) * .14f;
                ShowAttack(a.Id, GlobalPosition, impact, radius * .65f, .42f);
                foreach (var e in Nearby(radius * .65f, impact)) Hit(e);
                break;
            case "acid_spit": case "spore_bloom":
                if (a.Id == "spore_bloom")
                {
                    if (held) target = Nearby(80).FirstOrDefault(e => e.Infected <= 0);
                    if (target == null) return;
                    target.Infected = 3;
                }
                target.AcidPower = .55f * p;
                target.Corrode(8);
                ShowAttack(a.Id, GlobalPosition, AimPoint(target), life: .36f);
                Hit(target, .5f);
                break;
            case "chain_lightning":
                ShowAttack(a.Id, GlobalPosition, AimPoint(target));
                Hit(target);
                foreach (var e in Nearby(105 * reach, origin).Where(e => e != target).Take(_castingUltimate ? 5 : held ? 1 : 2))
                {
                    ShowAttack(a.Id, AimPoint(target), AimPoint(e));
                    Hit(e, .8f);
                }
                break;
            case "velocity_cannon":
                ShowAttack(a.Id, GlobalPosition, AimPoint(target));
                Hit(target, .6f + Mathf.Min(2, Velocity.Length() / MoveSpeed));
                break;
            case "judgment_mark":
                if (held) target = Nearby(240).FirstOrDefault(e => e.Judgment == 0);
                if (target == null) return;
                target.Marked = 3 * (1 + Stats["mark_duration"]);
                target.Judgment = 3 * p;
                ShowAttack(a.Id, GlobalPosition, AimPoint(target), life: .48f);
                break;
            case "executioner":
                ShowAttack(a.Id, GlobalPosition, AimPoint(target), life: .36f);
                Hit(target, target.CurrentHealth < .3f * target.MaxHealth ? 2 : 1);
                break;
        }
    }

    private bool Shielded => _shield + _normal.Shield + _ultimate.Shield > 0 || Buff("mirror_coil") > 0 ||
        Buff("kiln_plating") > 0 || Buff("backdraft") > 0 || Buff("ice_aegis") > 0;

    private void Protection(string id, float p, bool held, float dt)
    {
        float capacity = _capacity * p * (1 + Stats["shield_capacity"]);
        switch (id)
        {
            case "repair_nanites":
                if (held) _held["regen"] = Velocity.Length() > 1 ? .03f * p : 0;
                else if (_repairDelay <= 0) { Store("regen", .04f * p, 2); _repairDelay = 5 * (1 + Stats["cooldown_time"]); }
                break;
            case "adaptive_shell": case "hardlight_shield":
                bool hard = id == "hardlight_shield";
                if (!held)
                {
                    _shield = Mathf.Max(_shield, capacity * (hard ? .2f : .12f));
                    Store("barrier", 1, hard ? 2 : 3);
                }
                else if (!hard) Running.Shield = Mathf.Min(capacity * .2f, Running.Shield + capacity * .05f * dt * (1 + Stats["shield_recharge"]));
                else if (_reactionDelay <= 0) Running.Shield = capacity * .15f;
                break;
            case "heat_screen":
                if (held && _reactionDelay > 0) return;
                foreach (var node in GetTree().GetNodesInGroup("hostile_bullets"))
                    if (node is BulletProjectile b && !b.IsQueuedForDeletion() && GlobalPosition.DistanceTo(b.GlobalPosition) < (held ? 45 : 80) * p)
                    {
                        b.QueueFree();
                        if (held) { _reactionDelay = .4f; break; }
                    }
                break;
            case "cold_snap":
                foreach (var e in Nearby(80 * p))
                    if (held) e.Chill(.2f * (1 + Stats["chill_duration"]));
                    else e.Distract(.6f * p * (1 + Stats["chill_duration"]));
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
                _isFailedLandingFalling = false;
                _failedLandingVisualBlend = 0;
                if (held) _held[id] = p;
                else Store(id, p, 1.5f * p);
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

    private float Defend(float raw, EnemyBase source, bool bullet, bool hazard)
    {
        bool contact = source != null && !bullet;
        if (contact && Buff("phase_skin") > 0 || hazard && Buff("purge") > 0) return 0;
        float dodge = Stats["dodge"] + (Velocity.Length() > MoveSpeed ? Buff("flash_step") : 0);
        if (!hazard && dodge > 0 && GD.Randf() < Mathf.Min(.35f, dodge)) return 0;
        float damage = raw;
        if (source?.Dread > 0) damage *= Mathf.Max(.2f, 1 - source.DreadStrength);
        foreach (string id in ProtectionOrder)
        {
            if (Buff(id) <= 0 || id == "ice_aegis" && !bullet || id == "mirror_coil" && hazard) continue;
            bool once = Timed(id) > 0;
            if (!once && _reactionDelay > 0 && id != "capacitor_guard") continue;
            float p = once ? Consume(id) : Buff(id);
            var owner = _ultimate.Held.ContainsKey(id) ? _ultimate : _normal;
            if (!once && id != "capacitor_guard") _reactionDelay = owner.Item.Active.IntervalSeconds * (1 + Stats["cooldown_time"]);
            float blocked = Mathf.Min(damage, id == "capacitor_guard" && !once ? damage * .25f * p : 2 * p);
            damage -= blocked;
            if (id == "capacitor_guard")
            {
                float gain = once ? blocked * .03f : Mathf.Min(.1f - owner.Earned, blocked * .03f);
                ChargeUltimate(gain);
                if (!once) owner.Earned += gain;
            }
            if (id == "ice_aegis" && source != null)
            {
                if (once) source.Distract(.5f * p);
                source.Chill(p * (1 + Stats["chill_duration"]));
            }
            if (id == "mirror_coil" && source != null)
                Callable.From(() => { if (IsInstanceValid(source)) HitMob(source, blocked * p * (1 + Stats["reflection_damage"]), MineralType.Solar); }).CallDeferred();
            if (id == "backdraft")
                Callable.From(() => Attack(SubmoduleCatalog.Active("blast_furnace"), p, false)).CallDeferred();
            if (damage <= 0) return 0;
        }
        float reduction = Stats["damage_taken"] + (IsGrinding ? Stats["grind_damage_taken"] : !IsOnFloor() ? Stats["air_damage_taken"] : 0)
            + (bullet ? Stats["projectile_damage_taken"] : contact ? Stats["contact_damage_taken"] : 0)
            + (CurrentHealth * 2 < MaxHealth ? Stats["low_life_damage_taken"] : 0);
        damage *= Mathf.Max(.5f, 1 + reduction);
        float mitigation = Buff("sanctuary") + (GlobalPosition.DistanceTo(_sanctuary) < 80 ? Buff("field") : 0)
            + .6f * Consume("kiln_plating") + (contact ? .35f * Sustained("kiln_plating") : 0)
            + (Velocity.Y > 0 ? .25f * Buff("softfall") : 0);
        damage *= Mathf.Max(.1f, 1 - mitigation);
        void Absorb(Channel c)
        {
            float absorbed = Mathf.Min(damage, c.Shield);
            if (absorbed > 0 && c.Item?.ActiveId == "hardlight_shield") _reactionDelay = 2;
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
