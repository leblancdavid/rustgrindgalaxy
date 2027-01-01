using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class PlayerController
{
    internal const float GrindGreen = .5f, GrindRed = .8f;
    internal const float GrindBuildSeconds = 2, GrindMaxBonus = .25f;
    public RiderStats Stats { get; } = new();
    private readonly EffectTimers _timers = new();
    private readonly Dictionary<string, ModuleType> _storedFamily = new();
    // Ultimate runs alongside the current trick. Keep timers, barriers and hit history separate.
    private sealed class Channel
    {
        public readonly Dictionary<string, float> Held = new();
        public readonly HashSet<ulong> Affected = new();
        public SubmoduleItem Item;
        // A swap can happen between Start and Complete, including after a
        // held channel stops. The original host owns the rest of that action.
        public ModuleInstance? Source;
        public float Duration;
        public ModuleType Host;
        public bool Ran;
        public int Attacks;
        // Time includes stops for the grind pose and Complete. ActiveTime only advances in motion.
        public float Time, ActiveTime, PowerBonus, NextTick, NextVisual, Distance, Earned, Shield;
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
    private float _clock => _timers.Clock;
    private float _approachSpeed;
    private float _shield, _bankedSpeed;
    private bool _airLiftUsed;
    internal float Cooldown(string id) => _timers.Cooldown(id);
    private void StartCooldown(string id, float seconds) =>
        _timers.StartCooldown(id, seconds * (1 + Stats["cooldown_time"]));
    private Vector2 _sanctuary;
    private EnemyBase _lock;
    private float _travelLeft, _flameTick, _scanTick;
    private float _leechBudget, _leechReset;
    public float ChannelPower => Intensity(_normal) * LiveBonus(TrickTrigger.During).Factor;
    public float UltimateChannelPower => Intensity(_ultimate);
    public float ChannelBuildup => _normal.Host is ModuleType.Grab or ModuleType.Grind &&
        _normal.Item?.Active.BuildsPower == true ? 1 + _normal.PowerBonus : 0;
    public float ChannelProgress
    {
        get
        {
            var c = _normal;
            if (c.Host is not (ModuleType.Grab or ModuleType.Grind) || c.Item == null) return -1;
            var a = c.Item.Active;
            return a.Mode switch
            {
                DuringMode.Pulse => Mathf.Clamp(1 - (c.NextTick - c.ActiveTime) / a.TickInterval(c.Host), 0, 1),
                DuringMode.Distance => Mathf.Min(1, c.Distance / a.DistancePixels),
                _ => -1
            };
        }
    }
    internal (string Trick, string Ultimate, bool Shield) EffectSources =>
        (_normal.Item?.ActiveId, _ultimate.Item?.ActiveId, _shield>0);

    internal IEnumerable<string> CurrentEffects(bool compact = false)
    {
        // Keep both live channels in the three-line ride readout even when
        // several passive effects and cooldowns are counting down.
        if (_normal.Item != null)
            yield return $"{_normal.Item.Active.Name}   ×{ChannelPower:0.##}" +
                (compact ? "" : $"   {_normal.ActiveTime:0.0}s elapsed");
        if (_ultimate.Item != null)
            yield return $"ULT  /  {_ultimate.Item.Active.Name}   ×{UltimateChannelPower:0.##}" +
                (compact ? "" : $"   {_ultimate.ActiveTime:0.0}s elapsed");
        if (_airLiftUsed) yield return "Air lift spent   ·   Land or catch a rail";
        if (_evadeReadyIn > 0) yield return $"Evade   {Mathf.Ceil(_evadeReadyIn*10)/10:0.0}s until ready";
        // The ride bar already counts down recovery in the Ultimate slot.
        if (!compact && UltimateRecovery > 0) yield return $"Ultimate   {Mathf.Ceil(UltimateRecovery*10)/10:0.0}s recovery";
        if (PrismReady && !_onPrismLine)
            yield return $"Lumen prism   {Mathf.Ceil(_prismSeconds*10)/10:0.0}s";
        foreach (var (text, until) in _synergyNotices)
            if (until > _clock) yield return text;
        foreach (var (id, effect) in _timers.Buffs)
            if (effect.Until > _clock && id != "magnet_radius" && (id != "barrier" || _shield > 0))
                yield return (id == "barrier" ? "Shield" : id.Capitalize()) +
                    (float.IsInfinity(effect.Until) ? "   ready" : $"   {effect.Until-_clock:0.0}s");
        foreach (var id in _pendingGround.Keys)
            yield return $"{id.Capitalize()}   stored until grounded";
        foreach (var (id, left) in _timers.Cooldowns)
            if (left > 0) yield return $"{SubmoduleCatalog.Active(id).Name}   {left:0.0}s cooldown";
    }
    public bool DischargeReady => Timed("discharge") > 0 || _normal.Item?.ActiveId == "static_discharge"
        || _ultimate.Item?.ActiveId == "static_discharge";
    private float Intensity(Channel c) => c.Item == null ? 0 : Output(c.Host, c.Item) * (1 + c.PowerBonus);
    private ModuleInstance Host(ModuleType type)
    {
        if (type == ModuleType.Ultimate) return _ultimate.Source ?? Loadout?.Ultimate;
        if (_normal.Source?.ModuleType == type) return _normal.Source;
        return type is ModuleType.Flip or ModuleType.Grab && ActiveTrickKey > 0
            ? Loadout?.TrickFor(ActiveTrickKey) : Loadout?.GetModule(type);
    }
    private float TrickSeconds(ModuleType type) => _normal.Source?.ModuleType == type
        ? _normal.Duration : Host(type)?.Trick?.Duration(type, Stats.TrickSpeed(type)) ?? 0;
    public int RepeatSlot => _sequence.RepeatSlot;
    public float NextRepeatPower => _sequence.NextPower;
    private float Output(ModuleType type, SubmoduleItem item) => item.Strength * Host(type).Trick.Rating(type) / 100
        * (type == ModuleType.Ultimate ? 1 : _sequence.Power);
    private float FrictionScale => Mathf.Max(.05f, 1 + Stats["coasting_friction"] - Buff("lubricant"));
    private float Timed(string id) => _timers.Value(id);
    private float Sustained(string id) => Mathf.Max(_normal.Held.GetValueOrDefault(id), _ultimate.Held.GetValueOrDefault(id));
    private float Buff(string id) => Mathf.Max(Timed(id), Sustained(id));
    private void Store(string id, float value, float seconds = 1.5f, ModuleType? family = null)
    {
        // Timers keep the strongest live application. Keep its originating trick too.
        if (family.HasValue && value >= Timed(id)) _storedFamily[id] = family.Value;
        _timers.Store(id, value, seconds, !_castingUltimate && _sequence.Power < 1);
    }
    private float Consume(string id) => _timers.Consume(id);

    private void ClearSockets()
    {
        _sequence.ResetRepeat();
        ResetSynergies();
        StopChannel();
        _ultimate.Stop();
        _normal.Source = _ultimate.Source = null;
        _overclockRemaining = UltimateRecovery = 0;
        _timers.Clear();
        _storedFamily.Clear();
        _pendingGround.Clear();
        _zones.Clear();
        _acidDrops.Clear();
        _acidHits.Clear();
        _shield = _bankedSpeed = _leechReset = _leechBudget = 0;
        _airLiftUsed = false;
        _evadeReadyIn = 0;
        _lock = null;
    }

    private void FireSlot(ModuleType type, TrickTrigger slot)
    {
        if (slot == TrickTrigger.OnStart && type != ModuleType.Grab)
            _sounds?.Play(type == ModuleType.Grind ? GameAudio.Cue.Grind :
                type == ModuleType.Ultimate ? GameAudio.Cue.Ultimate : GameAudio.Cue.Trick);
        if (slot == TrickTrigger.OnComplete && type != ModuleType.Grind)
            _sounds?.Play(type == ModuleType.Grab ? GameAudio.Cue.Release :
                type == ModuleType.Ultimate ? GameAudio.Cue.Down : GameAudio.Cue.Catch);
        // Count starts even with an empty start socket or a canceled trick.
        if (slot == TrickTrigger.OnStart && type != ModuleType.Ultimate)
        {
            _sequence.Start(type == ModuleType.Grind ? -1 : ActiveTrickKey, Host(type)?.InstanceId);
            _normal.Time = 0;
            _normal.Ran = false;
            _normal.Attacks = 0;
            _shatter = ShatterOutcome.None;
            _bonuses = _chain.Start(Host(type));
        }
        var item = Host(type)?.Trick?.Slots.GetValueOrDefault(slot);
        if (item != null) Activate(type, item.Active, Output(type, item), false, 0,
            type == ModuleType.Ultimate ? default : LiveBonus(slot));
        if (slot == TrickTrigger.OnComplete && type != ModuleType.Ultimate)
        {
            var host = Host(type);
            if (_normal.Ran && LiveBonus(TrickTrigger.During).Percent > 0)
                FinishAssistance(host);
            _chain.Complete(host, _normal.Time, Mathf.Abs(GrindBalance) < GrindGreen, Loadout);
        }
    }

    private void StartChannel(ModuleType type)
    {
        StopChannel();
        Running.Host = type;
        Running.Item = Host(type)?.Trick?.Slots.GetValueOrDefault(TrickTrigger.During);
        Running.LastPoint = GlobalPosition;
        Running.Ran = false;
        Running.Time = Running.ActiveTime = Running.PowerBonus = 0;
        Running.NextTick = Running.NextVisual = Running.Distance = Running.Earned = 0;
        if (type == ModuleType.Grab) Diagnostics?.HoldGrab(ActiveTrickKey,0);
        RunChannel(0);
    }

    private void StopChannel() => Running.Stop();

    private void CountDuringAttack()
    {
        if (Running.Host is not (ModuleType.Flip or ModuleType.Grab)) return;
        _normal.Attacks++;
        Diagnostics?.DuringAttack(ActiveTrickKey);
    }

    private void RunChannel(float dt, float railDistance = 0)
    {
        var c = Running;
        if (c.Item == null) return;
        var a = c.Item.Active;
        c.ActiveTime += dt;
        // Build between pulses, including when the previous pulse missed.
        if (a.BuildsPower && c.Host == ModuleType.Grab)
            c.PowerBonus = Mathf.Min(1, c.ActiveTime / Stats.GripBuildSeconds);
        else if (a.BuildsPower && c.Host == ModuleType.Grind)
        {
            float drift = Mathf.Abs(GrindBalance);
            float rate = drift < GrindGreen ? 1 : drift >= GrindRed ? -1 : 0;
            c.PowerBonus = Mathf.Clamp(c.PowerBonus + rate * dt * GrindMaxBonus / GrindBuildSeconds, 0, GrindMaxBonus);
        }
        if (a.Mode == DuringMode.Distance)
        {
            // TravelRail measures along each span, excluding joint offsets and platform motion.
            if (c.Host == ModuleType.Grind)
            {
                if (railDistance <= 0) return;
                c.Distance += railDistance;
                // A joint can split the last pixel across two normalized span coordinates.
                if (Mathf.IsEqualApprox(c.Distance, a.DistancePixels)) c.Distance = a.DistancePixels;
            }
            else
            {
                c.Distance += c.LastPoint.DistanceTo(GlobalPosition);
                c.LastPoint = GlobalPosition;
            }
            if (c.Distance < a.DistancePixels) return;
            c.Distance -= a.DistancePixels;
        }
        else if (a.Mode == DuringMode.Pulse || a.Role == SubmoduleRole.Offense && a.Mode == DuringMode.Continuous
            || a.Id is "thermal_scan" or "trajectory_lens" or "survey_pulse" or "prospector" or "breach_charge")
        {
            if (c.ActiveTime + .00001f < c.NextTick) return;
            c.NextTick += a.TickInterval(c.Host, Stats);
        }
        float power = Intensity(c);
        // A slower flip already gets more ticks. Divide its fixed attack budget between them.
        if (c.Host == ModuleType.Flip && a.TimedAttack)
        {
            power *= Mathf.Ceil(.5f / a.TickSeconds) / a.FlipTicks(TrickSeconds(c.Host));
        }
        // Contact checks run every physics frame. Count only new contacts.
        if (a.Role == SubmoduleRole.Offense && a.Mode != DuringMode.PerTarget) CountDuringAttack();
        Activate(c.Host, a, power, true, dt, c == _normal ? LiveBonus(TrickTrigger.During) : default);
        c.Ran = true;
    }

    private void TickSockets(float dt)
    {
        _timers.Advance(dt);
        if (_clock >= _leechReset) { _leechBudget = .1f * _capacity; _leechReset = _clock + 1; }
        _approachSpeed = Velocity.X;
        if (IsOnFloor() && !IsGrinding && _pendingGround.Count > 0)
        {
            foreach (var (key, value) in _pendingGround) Store(key, value, 1.5f * (1 + Stats["boost_duration"]));
            _pendingGround.Clear();
        }
        if (IsGrabbing && !IsGrabInputHeld()) _grabReleased = true;
        if (IsGrinding || IsFlipping || HoldingGrab)
        {
            _normal.Time += dt;
            if (HoldingGrab)
            {
                // Count the full grip even without a chip. Pulses stop at release.
                Diagnostics?.HoldGrab(ActiveTrickKey,dt);
                if (!GrabReleaseDue) RunChannel(dt);
            }
            else if (IsGrinding && !TravellingRail)
            {
                // Freeze progress through a stall. Fixed coverage stays in effect.
                if (_normal.Item?.Active.BuildsPower == true) _held.Clear();
            }
            else if (!IsFlipping || _channelTime < TrickSeconds(ModuleType.Flip) - .00001f) RunChannel(dt);
        }
        _timers.Recharge(dt, Buff("relay"), Stats["shield_recharge"]);
        Repair(_capacity * dt * (Stats["life_regen"] + Buff("regen")));
        if (Timed("barrier") == 0) _shield = 0;
        if (Timed("travel") > 0)
        {
            _travelLeft -= Velocity.Length() * dt;
            if (_travelLeft <= 0) ChargeUltimate(Consume("travel"));
        }
        if (Sustained("momentum") > 0) _bankedSpeed = Mathf.Max(_bankedSpeed, Velocity.Length());
        if (Timed("flame") > 0 && _clock >= _flameTick)
        {
            _flameTick = _clock + .15f;
            Attack(_storedFamily["flame"], SubmoduleCatalog.Active("flamethrower"), Timed("flame"), true);
        }
        if (Timed("discharge") > 0 && Nearby(SubmoduleCatalog.DischargeRange)
            .MinBy(e => GlobalPosition.DistanceSquaredTo(e.GlobalPosition)) is { } contact)
        {
            float p = Consume("discharge");
            var point = AimPoint(contact);
            ShowAttack("static_discharge", RiderCenter, point, 55);
            foreach (var target in Nearby(55, contact.GlobalPosition))
                HitMob(target, (target == contact ? 2.8f : 1.6f) * p, MineralType.Solar,
                    incoming: target == contact ? RiderCenter.DirectionTo(point) : point.DirectionTo(AimPoint(target)),
                    ability: "static_discharge", family: _storedFamily["discharge"]);
        }
        if (_clock >= _scanTick)
        {
            _scanTick = _clock + .25f;
            if (Buff("trajectory_lens") > 0 || Buff("survey_pulse") > 0)
            {
                bool survey = Buff("survey_pulse") > 0;
                if (survey && GetParent() is World world)
                {
                    Vector2 objective = world.ExtractionZone.GlobalPosition;
                    foreach (var node in GetTree().GetNodesInGroup("route_beacons"))
                        if (node is RespawnBeacon { Activated: false } beacon && beacon.GlobalPosition.X > GlobalPosition.X
                            && beacon.GlobalPosition.X < objective.X) objective = beacon.GlobalPosition;
                    CombatPulse?.Invoke(GlobalPosition + (objective - GlobalPosition).LimitLength(155), 20, Colors.LightYellow);
                }
                Vector2 last = GlobalPosition;
                float gravity = (float)ProjectSettings.GetSetting("physics/2d/default_gravity") * GravityScale;
                float fallScale = Mathf.Max(.15f, 1 + Stats["fall_gravity"] - Buff("lift"))
                    * (HoldingGrab ? _grabEffects.HangTimeGravityMultiplier : 1);
                float apex = gravity > 0 ? Mathf.Max(0, -Velocity.Y / gravity) : 0;
                float horizon = 20 * (1 + Sustained("trajectory_horizon"));
                for (int i = 1; i <= Mathf.CeilToInt(horizon); i++)
                {
                    float t = Mathf.Min(i,horizon) * .08f;
                    float fall = Mathf.Max(0, t - apex);
                    Vector2 point = GlobalPosition + Velocity * t + Vector2.Down * (.5f * gravity * (t*t + (fallScale-1)*fall*fall));
                    using var ray = PhysicsRayQueryParameters2D.Create(last, point, 1);
                    using var hit = GetWorld2D().DirectSpaceState.IntersectRay(ray);
                    if (hit.Count > 0)
                    {
                        Vector2 normal = (Vector2)hit["normal"];
                        var landing = (Vector2)hit["position"];
                        bool danger = GetTree().GetNodesInGroup("breakables").OfType<ShockHazard>()
                            .Any(h => h.Suppressed < t && h.GlobalPosition.DistanceTo(landing) < 32);
                        CombatPulse?.Invoke(landing, 18, !danger && IsWithinLandingTolerance(normal.Angle() + Mathf.Pi / 2) ? Colors.Cyan : Colors.Red);
                        break;
                    }
                    last = point;
                }
            }
            if (Buff("rail_magnet") > 0 || Buff("survey_pulse") > 0)
                foreach (var node in GetTree().GetNodesInGroup(GrindRail.RailGroupName))
                    if (node is GrindRail rail && GlobalPosition.DistanceTo(rail.GlobalPosition) < 320 * (1 + Sustained("survey_reach")))
                        CombatPulse?.Invoke(rail.GetPointAtProgress(.5f), 16, Colors.SkyBlue);
            if (Buff("thermal_scan") > 0)
                foreach (var node in GetTree().GetNodesInGroup("breakables"))
                    if (node is Node2D n && GlobalPosition.DistanceTo(n.GlobalPosition) < 250 * Buff("thermal_scan"))
                        CombatPulse?.Invoke(n.GlobalPosition, 26, n is ShockHazard ? Colors.Red : Colors.Orange);
            if (Buff("prospector") > 0)
            {
                MineralPickup nearest = null;
                foreach (var node in GetTree().GetNodesInGroup("salvage"))
                    if (node is MineralPickup m)
                    {
                        if (Sustained("prospector") > 0 && GlobalPosition.DistanceTo(m.GlobalPosition) < 260 * (1 + Sustained("prospector_reach")))
                            CombatPulse?.Invoke(m.GlobalPosition, 14, EquipmentArt.Mineral(m.Mineral));
                        if (nearest == null || GlobalPosition.DistanceTo(m.GlobalPosition) < GlobalPosition.DistanceTo(nearest.GlobalPosition))
                            nearest = m;
                    }
                if (nearest != null)
                {
                    var color = EquipmentArt.Mineral(nearest.Mineral);
                    CombatPulse?.Invoke(GlobalPosition + (nearest.GlobalPosition - GlobalPosition).LimitLength(135), 24, color);
                }
            }
        }
        TickZones();
        TickCausticWake(dt);
    }

    public bool BonusMaterial() => Consume("crate") > 0 || GD.Randf() < Stats["extra_crate_material"] + Buff("reclaimer");

    private Node2D? Utility(string id, float normal, bool held, SocketBonus bonus)
    {
        float p = normal * bonus.Factor;
        // Scans and lock use fixed base ranges. Limit prediction work to the hold and synergy bonuses.
        float reach = held ? (1 + Running.PowerBonus) * bonus.Factor : 1;
        Node2D? destination = null;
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
                destination = mark;
                break;
            case "thermal_scan": case "prospector": case "trajectory_lens": case "survey_pulse":
                Apply(id, held && id == "thermal_scan" ? p : normal,
                    p * (id == "trajectory_lens" ? 2 : id == "prospector" ? 5 : 4));
                if (held && id != "thermal_scan")
                    _held[id switch { "trajectory_lens" => "trajectory_horizon", "survey_pulse" => "survey_reach",
                        _ => "prospector_reach" }] = reach - 1;
                break;
            case "salvage_magnet":
                // Loot also uses magnet power for pull speed. Only extend its reach.
                float radius = (held ? 25 : 75) * normal;
                Apply("magnet", radius / 45, .55f);
                if (bonus.Percent > 0) Apply("magnet_radius", radius * bonus.Factor, .55f);
                break;
            case "reclaimer":
                if (held) _held[id] = Mathf.Min(1, .3f * p);
                else Store("crate", p, 4 * p);
                break;
            case "rail_magnet": Apply(id, .65f * p, 2); break;
            case "cryo_lock":
                foreach (var hazard in GetTree().GetNodesInGroup("breakables").OfType<ShockHazard>()
                    .Where(h => GlobalPosition.DistanceTo(h.GlobalPosition) <= (held ? 65 * p : 240 * normal))
                    .OrderBy(h => GlobalPosition.DistanceSquaredTo(h.GlobalPosition)))
                {
                    hazard.Suppressed = Mathf.Max(hazard.Suppressed, held ? .1f : 3 * p);
                    destination ??= hazard;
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
                else _timers.Recharge(.5f * p);
                break;
            case "target_lock":
                _lock = Aim(rangeScale: reach);
                destination = _lock;
                Apply("lock", p, 3 * p);
                if (_lock != null) _lock.LockRemaining = Mathf.Max(_lock.LockRemaining, (held ? .1f : 3 * p) * (1 + Stats["mark_duration"]));
                break;
            case "combo_keeper":
                if (held) _held[id] = .35f * p;
                else _sequence.Extend(.5f * p);
                break;
            case "threat_fade":
                Apply(id, p, 2 * p);
                if (!held) foreach (var mob in Nearby(240)) mob.Distract(.4f * normal);
                break;
            case "null_signal":
                float delay = p * (1 + Stats["interrupt_delay"]);
                if (!held)
                {
                    var caster = Aim(eligible: e => e.Telegraphing);
                    caster?.Interrupt(delay);
                    destination = caster;
                }
                else foreach (var mob in Nearby(80))
                    if (_affected.Add(mob.GetInstanceId()))
                    {
                        mob.Distract(.45f * delay);
                        destination ??= mob;
                    }
                break;
            case "entropy_tag":
                foreach (var mob in held ? Nearby(80) : new[] { Aim() })
                {
                    if (mob == null) break;
                    destination ??= mob;
                    mob.Curse = Mathf.Max(mob.Curse, (held ? .05f : 3) * (1 + Stats["curse_duration"]));
                    mob.CurseStrength = (held ? .12f : .2f) * p;
                }
                break;
        }
        return destination;
    }

    private void Activate(ModuleType family, SubmoduleActive a, float power, bool held, float dt, SocketBonus bonus)
    {
        // All bindings and the Ultimate share one airborne correction. A channel
        // only eases gravity, and a stored launch still needs a surface.
        if (!held && a.Id is "blast_lift" or "updraft" or "ghost_descent")
        {
            if (a.Id == "ghost_descent" && (IsGrinding || IsOnFloor() || Velocity.Y + _pendingBoostImpulse.Y <= 0)) return;
            if (!IsGrinding && !IsOnFloor())
            {
                if (_airLiftUsed) return;
                _airLiftUsed = true;
            }
        }
        if (!held && a.Id == "flash_step" && _evadeReadyIn > 0) return;
        if (_castingUltimate && a.Role != SubmoduleRole.Offense && (!held || _ultimate.Time >= _nextFlare))
        {
            if (held) _nextFlare = _ultimate.Time + .32f;
            UltimateFlare?.Invoke(RiderCenter, a.Mineral, a.Role, held);
        }
        // Continuous slots run every physics tick. Give each channel its own visual cadence.
        bool needsCue = a.Role != SubmoduleRole.Offense || a.Id == "static_discharge" || held && a.Id == "void_rupture";
        if (a.Id == "repair_nanites" && !held && Cooldown(a.Id) > 0) return;
        bool emit = needsCue && (!held || Running.ActiveTime >= Running.NextVisual);
        var center = RiderCenter;
        var direction = GetVisualTravelDirection();
        Node2D? destination = null;
        _firstHit = 0;
        if (a.Role == SubmoduleRole.Offense) Attack(family, a, power, held, bonus.Factor);
        else if (a.Role == SubmoduleRole.Movement) MoveEffect(a.Id, power, held, dt, bonus);
        else if (a.Role == SubmoduleRole.Defense) Protection(family, a.Id, power, held, dt, bonus);
        else destination = Utility(a.Id, power, held, bonus);
        if (bonus.Percent > 0 && (!held || !Running.Ran))
            AnnounceSynergy(a, power, held, bonus);
        if (!emit) return;
        if (held) Running.NextVisual = Running.ActiveTime + .48f;
        bool field = a.Id == "sanctuary" && !held;
        ShowAttack(a.Id, center, field ? _sanctuary : center + Vector2.Right * direction,
            life: field ? 2 : .48f, follow: !field, activation: true, target: destination, held: held);
    }

    // Account for other sockets firing this tick. A faster pad or downhill
    // entry keeps its speed, but chips cannot accelerate it further.
    private void PushHorizontal(float impulse)
    {
        float speed = IsGrinding ? _railSpeed : Velocity.X + _pendingBoostImpulse.X;
        float limit = IsGrinding ? RailSpeedLimit : MaxRailSpeed;
        float room = Mathf.Max(0, limit - Mathf.Sign(impulse) * speed);
        impulse = Mathf.Sign(impulse) * Mathf.Min(Mathf.Abs(impulse), room);
        if (IsGrinding) _railSpeed += impulse;
        else _pendingBoostImpulse.X += impulse;
    }

    private void Thrust(float amount) => PushHorizontal(GetVisualTravelDirection() * amount);

    private float RestoreMomentum(float speed)
    {
        float strength = Mathf.Max(Consume("momentum"), Sustained("momentum"));
        float bank = Mathf.Min(_bankedSpeed, IsGrinding ? RailSpeedLimit : MaxRailSpeed);
        if (strength <= 0 || Mathf.Abs(speed) >= bank) return speed;
        float sign = Mathf.IsZeroApprox(speed) ? GetVisualTravelDirection() : Mathf.Sign(speed);
        return Mathf.Lerp(speed, sign * bank, Mathf.Min(1, strength));
    }

    private void MoveEffect(string id, float normal, bool held, float dt, SocketBonus bonus)
    {
        normal = Mathf.Min(3, normal);
        float p = Mathf.Min(3, normal * bonus.Factor);
        float input = RideAxis();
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
                Thrust((held ? 240 * dt : 90) * burst * extra);
                break;
            case "blast_lift": case "updraft":
                if (IsGrinding || IsOnFloor()) Store("launch", .2f * p, 2);
                else if (held) _held["lift"] = (id == "blast_lift" ? .65f : .4f) * p;
                else _pendingBoostImpulse.Y -= (id == "blast_lift" ? 130 : 80) * p;
                break;
            case "afterburner": Ground(id, p * (held ? .35f * Mathf.Min(1, .2f + Running.ActiveTime / 2) : .25f)); break;
            case "lubricant_burst": Ground("lubricant", p * (held ? .45f : .6f)); break;
            case "spring_tendon": Store("launch", p * (held ? .35f * Mathf.Min(1, .2f + Running.ActiveTime) : .25f), float.PositiveInfinity); break;
            case "rebound": Store("bounce", p * (held ? Mathf.Min(1, .3f + Running.ActiveTime) : .65f), float.PositiveInfinity); break;
            case "vector_jets":
                if (held) _held["jets"] = p;
                else PushHorizontal(input * 120 * p);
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
                if (held) _held["momentum"] = normal;
                else Store("momentum", normal, 2 * bonus.Factor);
                break;
            case "balance_servo":
                if (held) _held["servo"] = p;
                else if (IsGrinding) _balanceValue *= Mathf.Max(0, 1 - .5f * p);
                else Store("center", .5f * p, float.PositiveInfinity);
                if (IsGrinding) break;
                if (!held) p = normal;
                goto case "gyroscope";
            case "gyroscope": case "guide_rails":
                float weight = Mathf.Min(1, p * (held ? 5 * dt : .55f));
                if (IsGrinding) _railRotationOffset *= 1 - weight;
                else
                {
                    float angle = _nearbyRail?.Angle ?? _groundTilt;
                    float before = _airRotation;
                    _airRotation = Mathf.LerpAngle(_airRotation, angle, weight);
                    _sequence.CorrectTurn(NormalizeAngle(_airRotation-before));
                    if (id == "guide_rails") PushHorizontal((Velocity.Length() * GetVisualTravelDirection() - Velocity.X) * weight);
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
                if (held) { _held["lift"] = .5f * p; _held["jets"] = .6f * normal; }
                else
                {
                    _pendingBoostImpulse.Y -= (Velocity.Y + _pendingBoostImpulse.Y) * Mathf.Min(1, normal);
                    if (bonus.Percent > 0) Store("lift", .5f, bonus.Grace(_sequence.Power));
                }
                break;
        }
    }
}
