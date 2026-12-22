using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class PlayerController
{
    public RiderStats Stats { get; } = new();
    private readonly Dictionary<string, (float Value, float Until)> _timed = new();
    // Q runs alongside the current trick. Keep timers, barriers and hit history separate.
    private sealed class Channel
    {
        public readonly Dictionary<string, float> Held = new();
        public readonly HashSet<ulong> Affected = new();
        public SubmoduleItem Item;
        public ModuleType Host;
        public float Time, NextTick, Distance, Earned, Shield;
        public Vector2 LastPoint;
        public void Stop()
        {
            Item = null;
            Held.Clear();
            Affected.Clear();
            Shield = 0;
        }
    }
    private readonly Channel _normal = new(), _ultimate = new();
    private bool _castingUltimate;
    private Channel Running => _castingUltimate ? _ultimate : _normal;
    private Dictionary<string, float> _held => Running.Held;
    private HashSet<ulong> _affected => Running.Affected;
    private float _channelTime => Running.Time;
    private readonly Dictionary<string, float> _pendingGround = new();
    private float _clock, _approachSpeed;
    private float _repairDelay, _reactionDelay, _shield, _bankedSpeed;
    private Vector2 _sanctuary;
    private EnemyBase _lock;
    private float _travelLeft, _flameTick, _scanTick;
    private float _leechBudget, _leechReset;
    private bool _comboExtended;
    public float ChannelPower => Intensity(_normal);
    public float UltimateChannelPower => Intensity(_ultimate);
    public bool DischargeReady => Timed("discharge") > 0 || _normal.Item?.ActiveId == "static_discharge"
        || _ultimate.Item?.ActiveId == "static_discharge";
    private float Intensity(Channel c) => c.Item == null ? 0 : Output(c.Host, c.Item)
        * (c.Host == ModuleType.Grab ? 1 + Mathf.Min(1, c.Time) : 1);
    private ModuleInstance Host(ModuleType type) => type is ModuleType.Flip or ModuleType.Grab && ActiveTrickKey > 0
        ? Loadout?.TrickFor(ActiveTrickKey) : Loadout?.GetModule(type);
    private float TrickSeconds(ModuleType type) => Host(type)?.Trick?.Duration(type, Stats["trick_speed"]) ?? 0;
    private float GrabPhaseTime(float time) => Host(ModuleType.Grab)?.Trick == null ? time : time * TrickSeconds(ModuleType.Grab) / .22f;
    private float Output(ModuleType type, SubmoduleItem item) => item.Strength * Host(type).Trick.Rating(type) / 100;
    private float FrictionScale => Mathf.Max(.05f, 1 + Stats["coasting_friction"] - Buff("lubricant"));
    private float Timed(string id) => _timed.TryGetValue(id, out var b) && b.Until > _clock ? b.Value : 0;
    private float Sustained(string id) => Mathf.Max(_normal.Held.GetValueOrDefault(id), _ultimate.Held.GetValueOrDefault(id));
    private float Buff(string id) => Mathf.Max(Timed(id), Sustained(id));
    private void Store(string id, float value, float seconds = 1.5f) => _timed[id] = (Mathf.Max(Timed(id), value), _clock + seconds);
    private float Consume(string id)
    {
        float value = Timed(id);
        _timed.Remove(id);
        return value;
    }

    private void ClearSockets()
    {
        StopChannel();
        _ultimate.Stop();
        _overclockRemaining = 0;
        _timed.Clear();
        _pendingGround.Clear();
        _zones.Clear();
        _shield = _repairDelay = _reactionDelay = _bankedSpeed = _leechReset = 0;
        _lock = null;
    }

    private void FireSlot(ModuleType type, TrickTrigger slot)
    {
        var item = Host(type)?.Trick?.Slots.GetValueOrDefault(slot);
        if (item != null) Activate(item.Active, Output(type, item), false, 0);
    }

    private void StartChannel(ModuleType type)
    {
        StopChannel();
        Running.Host = type;
        Running.Item = Host(type)?.Trick?.Slots.GetValueOrDefault(TrickTrigger.During);
        Running.LastPoint = GlobalPosition;
        Running.Time = Running.NextTick = Running.Distance = Running.Earned = 0;
        RunChannel(0);
    }

    private void StopChannel() => Running.Stop();

    private void RunChannel(float dt)
    {
        var c = Running;
        if (c.Item == null) return;
        var a = c.Item.Active;
        if (a.Mode == DuringMode.Distance)
        {
            c.Distance += c.LastPoint.DistanceTo(GlobalPosition);
            c.LastPoint = GlobalPosition;
            if (c.Distance < a.DistancePixels) return;
            c.Distance -= a.DistancePixels;
        }
        else if (a.Mode == DuringMode.Pulse || a.Role == SubmoduleRole.Offense && a.Mode == DuringMode.Continuous
            || a.Id is "thermal_scan" or "trajectory_lens" or "survey_pulse" or "prospector" or "breach_charge")
        {
            if (c.Time + .00001f < c.NextTick) return;
            c.NextTick += a.IntervalSeconds > 0 ? a.IntervalSeconds : .15f;
        }
        float power = Intensity(c);
        // A slower flip already gets more ticks. Divide its fixed attack budget between them.
        if (c.Host == ModuleType.Flip && a.Role == SubmoduleRole.Offense &&
            a.Mode is DuringMode.Pulse or DuringMode.Continuous)
        {
            float interval = a.IntervalSeconds > 0 ? a.IntervalSeconds : .15f;
            float ticks = Mathf.Ceil(TrickSeconds(c.Host) / interval - .0001f);
            power *= Mathf.Ceil(.5f / interval) / Mathf.Max(1, ticks);
        }
        Activate(a, power, true, dt);
    }

    private void TickSockets(float dt)
    {
        _clock += dt;
        if (_clock >= _leechReset) { _leechBudget = .1f * _capacity; _leechReset = _clock + 1; }
        _approachSpeed = Velocity.X;
        if (IsOnFloor() && !IsGrinding && _pendingGround.Count > 0)
        {
            foreach (var (key, value) in _pendingGround) Store(key, value, 1.5f * (1 + Stats["boost_duration"]));
            _pendingGround.Clear();
        }
        if (HasActiveTrick() || IsGrinding)
        {
            if (IsGrinding || IsFlipping || HoldingGrab && IsGrabInputHeld())
            {
                _normal.Time += dt;
                if (IsGrinding && Mathf.Abs(_railSpeed) <= .1f) _held.Clear();
                else if (!IsFlipping || _channelTime < TrickSeconds(ModuleType.Flip) - .00001f) RunChannel(dt);
            }
        }
        _reactionDelay -= dt * (1 + Stats["shield_recharge"] + Buff("relay"));
        _repairDelay -= dt * (1 + Buff("relay"));
        Repair(_capacity * dt * (Stats["life_regen"] + Buff("regen")));
        if (Timed("barrier") == 0) _shield = 0;
        if (Timed("travel") > 0)
        {
            _travelLeft -= Velocity.Length() * dt;
            if (_travelLeft <= 0) ChargeUltimate(Consume("travel"));
        }
        if (Buff("momentum") > 0)
        {
            if (Sustained("momentum") > 0) _bankedSpeed = Mathf.Max(_bankedSpeed, Velocity.Length());
            if (IsGrinding || IsOnFloor())
            {
                Thrust(Mathf.Max(0, _bankedSpeed - Velocity.Length()) * Mathf.Min(1, Buff("momentum")));
                Consume("momentum");
            }
        }
        if (Timed("flame") > 0 && _clock >= _flameTick)
        {
            _flameTick = _clock + .15f;
            Attack(SubmoduleCatalog.Active("flamethrower"), Timed("flame"), true);
        }
        if (Timed("discharge") > 0)
            foreach (var enemy in Nearby(32))
            {
                float p = Consume("discharge");
                ShowAttack("static_discharge", GlobalPosition, AimPoint(enemy), 55);
                foreach (var target in Nearby(55, enemy.GlobalPosition)) HitMob(target, 2 * p, MineralType.Solar);
                break;
            }
        if (_clock >= _scanTick)
        {
            _scanTick = _clock + .25f;
            if (Buff("trajectory_lens") > 0 || Buff("survey_pulse") > 0)
            {
                bool survey = Buff("survey_pulse") > 0;
                if (survey && GetParent() is World world)
                {
                    Vector2 gate = world.ExtractionZone.GlobalPosition;
                    CombatPulse?.Invoke(GlobalPosition + (gate - GlobalPosition).LimitLength(155), 20, Colors.LightYellow);
                }
                Vector2 last = GlobalPosition;
                for (int i = 1; i <= 20; i++)
                {
                    float t = i * .08f;
                    Vector2 point = GlobalPosition + Velocity * t + Vector2.Down * (490 * GravityScale * t * t);
                    using var ray = PhysicsRayQueryParameters2D.Create(last, point, 1);
                    using var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
                    if (hit.Count > 0)
                    {
                        Vector2 normal = (Vector2)hit["normal"];
                        CombatPulse?.Invoke((Vector2)hit["position"], 18, IsWithinLandingTolerance(normal.Angle() + Mathf.Pi / 2) ? Colors.Cyan : Colors.Red);
                        break;
                    }
                    last = point;
                }
            }
            if (Buff("rail_magnet") > 0 || Buff("survey_pulse") > 0)
                foreach (var node in GetTree().GetNodesInGroup(GrindRail.RailGroupName))
                    if (node is GrindRail rail && GlobalPosition.DistanceTo(rail.GlobalPosition) < 320)
                        CombatPulse?.Invoke(rail.GetPointAtProgress(.5f), 16, Colors.SkyBlue);
            if (Buff("thermal_scan") > 0)
                foreach (var node in GetTree().GetNodesInGroup("breakables"))
                    if (node is Node2D n && GlobalPosition.DistanceTo(n.GlobalPosition) < 250 * Buff("thermal_scan"))
                        CombatPulse?.Invoke(n.GlobalPosition, 26, n is ShockHazard ? Colors.Red : Colors.Orange);
            if (Buff("prospector") > 0)
            {
                MineralPickup nearest = null;
                foreach (var node in GetTree().GetNodesInGroup("salvage"))
                    if (node is MineralPickup m && (nearest == null || GlobalPosition.DistanceTo(m.GlobalPosition) < GlobalPosition.DistanceTo(nearest.GlobalPosition)))
                        nearest = m;
                if (nearest != null)
                {
                    var color = nearest.Mineral switch
                    {
                        MineralType.Azure => Colors.SkyBlue, MineralType.Verdant => Colors.GreenYellow,
                        MineralType.Cinder => Colors.OrangeRed, MineralType.Solar => Colors.Gold,
                        MineralType.Lumen => Colors.White, _ => Colors.Violet
                    };
                    CombatPulse?.Invoke(GlobalPosition + (nearest.GlobalPosition - GlobalPosition).LimitLength(135), 24, color);
                }
            }
        }
        TickZones();
    }

    public bool BonusMaterial() => Consume("crate") > 0 || GD.Randf() < Stats["extra_crate_material"] + Buff("reclaimer");

    private void Utility(string id, float p, bool held, float dt)
    {
        void Apply(string key, float value, float seconds)
        {
            if (held) _held[key] = value;
            else Store(key, value, seconds);
        }
        switch (id)
        {
            case "breach_charge":
                foreach (var node in GetTree().GetNodesInGroup("breakables"))
                    if (node is LootProp prop && GlobalPosition.DistanceTo(prop.GlobalPosition) <= (held ? 40 : 80) * p * (1 + Stats["break_radius"]))
                        prop.CollectAndShatter(this);
                break;
            case "smelter":
                var mark = held ? Nearby(80).FirstOrDefault(e => e.Tagged <= 0) : Aim();
                if (mark != null) mark.Tagged = 4 * p * (1 + Stats["mark_duration"]);
                break;
            case "thermal_scan": case "prospector": case "trajectory_lens": case "survey_pulse":
                Apply(id, p, p * (id == "trajectory_lens" ? 2 : id == "prospector" ? 5 : 4));
                break;
            case "salvage_magnet": Apply("magnet", (held ? .56f : 1.67f) * p, .55f); break;
            case "reclaimer":
                if (held) _held[id] = .3f * p;
                else Store("crate", p, 4 * p);
                break;
            case "rail_magnet": Apply(id, .65f * p, 2); break;
            case "cryo_lock":
                foreach (var hazard in GetTree().GetNodesInGroup("breakables").OfType<ShockHazard>()
                    .Where(h => GlobalPosition.DistanceTo(h.GlobalPosition) <= (held ? 65 : 240) * p)
                    .OrderBy(h => GlobalPosition.DistanceSquaredTo(h.GlobalPosition)))
                {
                    hazard.Suppressed = Mathf.Max(hazard.Suppressed, held ? .1f : 3 * p);
                    if (!held) break;
                }
                break;
            case "overcharger": Apply(id, (held ? .2f : .3f) * p, 2); break;
            case "dynamo":
                if (!held) { _travelLeft = 120; Store("travel", .05f * p, 3); }
                else
                {
                    float gain = Mathf.Min(.12f - Running.Earned, .02f * p);
                    ChargeUltimate(gain);
                    Running.Earned += gain;
                }
                break;
            case "relay":
                if (held) _held[id] = .25f * p;
                else { _repairDelay -= .5f * p; _reactionDelay -= .5f * p; }
                break;
            case "target_lock":
                _lock = Aim();
                Apply("lock", p, 3 * p);
                if (_lock != null) _lock.Marked = (held ? .1f : 3 * p) * (1 + Stats["mark_duration"]);
                break;
            case "combo_keeper":
                if (held) _held[id] = .35f * p;
                else if (!_comboExtended) { _comboExtended = true; _comboWindow += .5f * p; }
                break;
            case "threat_fade":
                Apply(id, p, 2 * p);
                if (!held) foreach (var mob in Nearby(240)) mob.Distract(.4f * p);
                break;
            case "null_signal": case "entropy_tag":
                foreach (var mob in held ? Nearby(80) : new[] { Aim() })
                {
                    if (mob == null) break;
                    if (id == "null_signal")
                    {
                        if (!held || _affected.Add(mob.GetInstanceId()))
                            mob.Distract(p * (held ? .45f : 1) * (1 + Stats["interrupt_delay"]));
                    }
                    else
                    {
                        mob.Curse = (held ? .05f : 3) * (1 + Stats["curse_duration"]);
                        mob.CurseStrength = (held ? .12f : .2f) * p;
                    }
                }
                break;
        }
    }

    private void Activate(SubmoduleActive a, float power, bool held, float dt)
    {
        if (_castingUltimate && a.Role != SubmoduleRole.Offense && (!held || _ultimate.Time >= _nextFlare))
        {
            if (held) _nextFlare = _ultimate.Time + .32f;
            UltimateFlare?.Invoke(GlobalPosition, a.Mineral, a.Role, held);
        }
        if (a.Role == SubmoduleRole.Offense) Attack(a, power, held);
        else if (a.Role == SubmoduleRole.Movement) MoveEffect(a.Id, power, held, dt);
        else if (a.Role == SubmoduleRole.Defense) Protection(a.Id, power, held, dt);
        else Utility(a.Id, power, held, dt);
    }

    private void Thrust(float amount)
    {
        float impulse = GetVisualTravelDirection() * amount;
        if (IsGrinding) _railSpeed += impulse;
        else _pendingBoostImpulse.X += impulse;
    }

    private void MoveEffect(string id, float p, bool held, float dt)
    {
        p = Mathf.Min(3, p);
        float input = Input.GetAxis("ui_left", "ui_right");
        float rate = held ? dt : 1;
        float burst = p * (1 + Stats["forward_burst"]);
        void Ground(string key, float value)
        {
            if (!IsOnFloor() && !IsGrinding)
                _pendingGround[key] = Mathf.Max(value, _pendingGround.GetValueOrDefault(key));
            else if (held) _held[key] = value;
            else Store(key, value, 1.5f * (1 + Stats["boost_duration"]));
        }
        switch (id)
        {
            case "rocket_kick": case "rail_accelerator":
                float extra = id == "rail_accelerator" && IsGrinding ? 2 : 1;
                Thrust(Mathf.Min((held ? 240 * dt : 90) * burst * extra, Mathf.Max(0, MaxRailSpeed - Mathf.Abs(Velocity.X))));
                break;
            case "blast_lift": case "updraft":
                if (IsGrinding || IsOnFloor()) Store("launch", .2f * p, 2);
                else if (held) _held["lift"] = (id == "blast_lift" ? .65f : .4f) * p;
                else _pendingBoostImpulse.Y -= (id == "blast_lift" ? 130 : 80) * p;
                break;
            case "afterburner": Ground(id, p * (held ? .35f * Mathf.Min(1, .2f + _channelTime / 2) : .25f)); break;
            case "lubricant_burst": Ground("lubricant", p * (held ? .45f : .6f)); break;
            case "spring_tendon": Store("launch", p * (held ? .35f * Mathf.Min(1, .2f + _channelTime) : .25f), 2); break;
            case "rebound": Store("bounce", p * (held ? Mathf.Min(1, .3f + _channelTime) : .65f), 5); break;
            case "vector_jets":
                if (held) _held["jets"] = p;
                else if (!IsGrinding) _pendingBoostImpulse.X += input * 120 * p;
                else _railSpeed += input * 120 * p;
                break;
            case "air_brake":
                if (!held || input * Velocity.X < 0) Thrust(-Mathf.Abs(Velocity.X) * Mathf.Min(.9f, (held ? 3 * dt : .4f) * p));
                break;
            case "quickshift":
                if (held) _held[id] = 1.5f * p;
                else if (input * Velocity.X < 0) Thrust(-Mathf.Abs(Velocity.X) * (1 + Mathf.Min(1.5f, p)));
                break;
            case "momentum_bank":
                if (!held || dt == 0) _bankedSpeed = Velocity.Length();
                if (held) _held["momentum"] = p;
                else Store("momentum", p, 2);
                break;
            case "balance_servo":
                if (held) _held["servo"] = p;
                else if (IsGrinding) _balanceValue *= Mathf.Max(0, 1 - .5f * p);
                else Store("center", .5f * p, 5);
                if (IsGrinding) break;
                goto case "gyroscope";
            case "gyroscope": case "guide_rails":
                float weight = Mathf.Min(1, p * (held ? 5 * dt : .55f));
                if (IsGrinding) _railRotationOffset *= 1 - weight;
                else
                {
                    float angle = _nearbyRail?.Angle ?? _groundTilt;
                    _airRotation = Mathf.LerpAngle(_airRotation, angle, weight);
                    if (id == "guide_rails") _pendingBoostImpulse.X += (Velocity.Length() * GetVisualTravelDirection() - Velocity.X) * weight;
                }
                break;
            case "shadow_dash":
                if (held)
                {
                    foreach (var mob in Nearby(40))
                        if (_affected.Add(mob.GetInstanceId())) Thrust(90 * burst);
                }
                else
                {
                    float distance = 60 * p * (1 + Stats["dash_distance"]);
                    if (IsGrinding)
                    {
                        _railProgress = Mathf.Clamp(_railProgress + _grindDirection * distance / _activeRail.Length, 0, 1);
                    }
                    else MoveAndCollide(Vector2.Right * GetVisualTravelDirection() * distance);
                }
                break;
            case "slipstream":
                var target = Aim(true);
                if (target != null) Thrust(Mathf.Min(150 * rate * p * (1 + Stats["pursuit_acceleration"]), Mathf.Max(0, GlobalPosition.DistanceTo(target.GlobalPosition) - 30)));
                break;
            case "ghost_descent":
                if (held) { _held["lift"] = .5f * p; _held["jets"] = .6f * p; }
                else if (!IsGrinding) _pendingBoostImpulse.Y -= Mathf.Max(0, Velocity.Y) * Mathf.Min(1, p);
                break;
        }
    }
}
