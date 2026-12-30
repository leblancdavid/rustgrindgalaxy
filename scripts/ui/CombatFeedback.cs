using Godot;
using System.Collections.Generic;
using Cue = PlayerController.AttackCue;

// Batch attacks in world space. Readouts and gauges use the HUD.
public partial class CombatFeedback : Node2D
{
    private Camera3D _camera, _rideCamera;
    private readonly ImmediateMesh _casts = new(), _debris = new();
    private ImmediateMesh _effects;
    private readonly ShaderMaterial _paint = SurfaceMaps.Effect("CombatPaint");
    private bool _building;
    private PlayerController _player;
    internal Vector2 RiderPosition { get; set; }
    private sealed class Cast
    {
        internal Cue Cue;
        internal SubmoduleRole Role;
        internal float Born, Started;
        internal int Hand = -1;
        internal Vector2 Mouth, Launch, End, AimOffset, Crest;
        internal bool Released;
    }
    private readonly List<Cast> _shots = new();
    private RiderModel _rider;
    private readonly List<(ulong Id, Vector2 Point, int Amount, int Left, Color Color, float Born, uint Sequence, Impact Style, bool Critical, bool Periodic)> _hits = new();
    private readonly List<(EnemyBase Enemy, float Until)> _bars = new();
    private readonly List<(string Kind, float Amount, float Born)> _hull = new();
    private readonly Vector2[] _numberPositions = new Vector2[12];
    private GameSettings _settings;
    private CombatDroneEnemy _boss;
    private float _time;
    private readonly List<(string Id, bool Ultimate, string Text, Color Color, float Until)> _captions = new();
    private static readonly Color Ink = new("13101f"), Hot = new("fff9ce");

    internal void Initialize(Camera3D camera, PlayerController player, RiderModel rider)
    {
        _camera = _rideCamera = camera;
        camera.GetParent().AddChild(new MeshInstance3D { Name = "AttackGeometry", Mesh = _casts,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        camera.GetParent().AddChild(new MeshInstance3D { Name = "ImpactGeometry", Mesh = _debris,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // Keep the smoke depth-sorted with scenery, then draw the hot strokes
        // above the plume even when two distant hits share a single mesh.
        _paint.RenderPriority = 1;
        camera.GetParent().AddChild(new MeshInstance3D { Name = "SmokeGeometry", Mesh = _smoke,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _player = player;
        _rider = rider;
        _settings = GetNode<GameState>("/root/GameState").Settings;
        _boss = player.GetParentOrNull<World>()?.ActiveLevel.Boss;
        player.HullFeedback += Hull;
        player.HullImpact += OnHullImpact;
        player.MagneticExit += MagneticBurst;
        player.CinderBurst += ThrowSparks;
        player.Intercepted += OnIntercepted;
        player.AttackShown += OnCast;
        player.ChillApplied += ShowHealth;
        player.DamageDealt += OnDamage;
        player.LandedTricks += Touchdown;
    }

    public override void _ExitTree()
    {
        if (_player == null) return;
        _player.AttackShown -= OnCast;
        _player.ChillApplied -= ShowHealth;
        _player.DamageDealt -= OnDamage;
        _player.LandedTricks -= Touchdown;
        _player.HullFeedback -= Hull;
        _player.HullImpact -= OnHullImpact;
        _player.MagneticExit -= MagneticBurst;
        _player.CinderBurst -= ThrowSparks;
        _player.Intercepted -= OnIntercepted;
    }

    private static Color Tint(MineralType? mineral) => mineral switch
    {
        MineralType.Cinder => new("ff6425"), MineralType.Verdant => new("9bed39"),
        MineralType.Azure => new("52dfff"), MineralType.Solar => new("ffcc23"),
        MineralType.Lumen => new("fff2ae"), MineralType.Umbra => new("bd70ff"), _ => Colors.White
    };

    private void OnCast(Cue cue)
    {
        // Start and During can resolve the same attack in one tick. Keep the
        // tracking version of that path, without double exposure or a false
        // miss when the first cast already marked or destroyed its target.
        if (!cue.Activation)
        {
            for (int i=_shots.Count-1; i>=0 && _shots[i].Born==_time; i--)
            {
                var previous = _shots[i].Cue;
                if (previous.Activation || previous.Id!=cue.Id || previous.Ultimate!=cue.Ultimate ||
                    previous.Relayed!=cue.Relayed || previous.From!=cue.From) continue;
                if (cue.Miss && !previous.Miss) return;
                if (previous.To!=cue.To || previous.Radius!=cue.Radius || previous.Miss!=cue.Miss) continue;
                if (!cue.Follow || previous.Follow) return;
                _shots.RemoveAt(i);
                break;
            }
        }
        var role = SubmoduleRole.Offense;
        if (cue.Id is not ("burst" or "cut" or "strike"))
        {
            var active = SubmoduleCatalog.Active(cue.Id);
            role = active.Role;
            cue = cue with { Tint = Tint(active.Mineral) };
            string text = (cue.Ultimate ? "ULT  /  " : "") + active.Name + (cue.Miss ? "   ·   No target" : "");
            var caption = (cue.Id, cue.Ultimate, text, cue.Miss ? new Color("c1c6d2") : cue.Tint, _time + .88f);
            int index = _captions.FindIndex(c => c.Id == cue.Id && c.Ultimate == cue.Ultimate);
            if (index >= 0) _captions[index] = caption;
            else _captions.Add(caption);
            if (_captions.Count > 3) _captions.RemoveAt(0);
            // Wake geometry comes straight from the live drops and their floor samples.
            if (cue.Id == "caustic_wake") return;
            if (cue.Id == "judgment_mark" && cue.Target is EnemyBase marked) ShowHealth(marked);
        }
        // Refresh tracking attacks instead of leaving a stack of cones behind the rider.
        float started = _time;
        int hand = -1;
        if (cue.Follow || cue.Miss)
            for (int i = _shots.Count - 1; i >= 0; i--)
                if (_shots[i].Cue.Id == cue.Id && _shots[i].Cue.Ultimate == cue.Ultimate &&
                    _shots[i].Cue.Activation == cue.Activation &&
                    (_shots[i].Cue.Miss || !cue.Miss && _shots[i].Cue.Follow))
                {
                    // A Start tag makes this target ineligible for the During
                    // pulse on the same tick. Keep the successful tether visible.
                    if (role==SubmoduleRole.Utility && !IsInstanceValid(cue.Target) &&
                        IsInstanceValid(_shots[i].Cue.Target)) return;
                    if (cue.Held && _shots[i].Cue.Held)
                    {
                        started = _shots[i].Started;
                        hand = _shots[i].Hand;
                    }
                    _shots.RemoveAt(i);
                }
        Vector2 offset = cue.Follow && !cue.Activation && IsInstanceValid(cue.Target)
            ? cue.To-cue.Target.GlobalPosition : default;
        _shots.Add(new() { Cue = cue, Born = _time, Started = started, Role = role, Hand = hand,
            Mouth = cue.From, Launch = cue.From, End = cue.To, AimOffset = offset });
    }

    internal Vector2 Plane(Vector3 p)
    {
        var hit = MissionView3D.AtDepth(_camera,p,FrontDepth);
        return new(hit.X,-hit.Y);
    }

    internal void PoseRider(float delta)
    {
        // A close-up may use a different lens in the same 3D viewport.
        _camera = _rideCamera.GetViewport().GetCamera3D() ?? _rideCamera;
        BeginHostileFrame();
        _tractors.Clear();
        _previousTime = _time;
        if (!_player.CanProcess()) return;
        Advance(delta);
        Cast movement = null, action = null;
        for (int i=_shots.Count-1;i>=0;i--)
        {
            var shot = _shots[i];
            var cue = shot.Cue;
            if (cue.Relayed) continue;
            if (IsInstanceValid(cue.Target))
            {
                if (cue.Activation || cue.Id == "judgment_mark")
                    shot.End = cue.Target is EnemyBase e ? PlayerController.AimPoint(e) : cue.Target.GlobalPosition;
                else if (cue.Follow) shot.End = cue.Target.GlobalPosition + shot.AimOffset;
            }
            if (_rider.GripHand>=0) shot.Hand = 1-_rider.GripHand;
            else if (shot.Hand < 0)
            {
                var local = _rider.Position;
                shot.Hand = (shot.End.X-local.X)*_rider.Facing < 0 ? 0 : 1;
            }
            if (_time-shot.Born >= Mathf.Min(.46f,cue.Lifetime) || cue.Id == "strike") continue;
            if (shot.Role == SubmoduleRole.Movement) movement ??= shot;
            else if (action == null || action.Role != SubmoduleRole.Offense && shot.Role == SubmoduleRole.Offense)
                action = shot;
        }
        if (!_player.IsRecovering && !_player.IsDead)
        {
            Pose(movement);
            Pose(action);
            _rider.Flinch(Reaction(_player));
        }
        void Pose(Cast cast)
        {
            if (cast == null) return;
            var cue = cast.Cue;
            float age = _time-cast.Started, duration = Mathf.Min(.46f,cue.Lifetime);
            float weight = 1-Mathf.SmoothStep(duration*.56f,duration,_time-cast.Born);
            if (cue.Activation) weight *= Mathf.SmoothStep(0,.075f,age);
            // Snap back on release, then let the wrist and vanes settle more slowly.
            float kick = _settings.ReducedMotion ? 0 :
                Mathf.SmoothStep(0,.052f,age)*(1-Mathf.SmoothStep(.052f,.21f,age));
            if (cue.Id is "cinder_mortar" or "velocity_cannon") kick *= 1.45f;
            else if (cast.Role==SubmoduleRole.Utility || cue.Miss) kick *= .48f;
            _rider.Perform(cue.Id,cast.Role,cast.End,cast.Hand,weight*(_settings.ReducedMotion ? .62f : 1),kick*weight);
        }
    }

    private void ResolveEmitters()
    {
        // The final grip, recovery brace and helmet glance have all been applied.
        foreach (var shot in _shots)
        {
            var cue = shot.Cue;
            if (cue.Relayed) continue;
            // Follow the wrist while the muzzle is hot, even on an instant
            // strike. Leave the impact, detached projectile and field in place.
            if (shot.Released && !cue.Follow && (_player.IsDead || _player.IsRecovering ||
                _time-shot.Born > Mathf.Min(.19f,cue.Lifetime*.75f) || cue.Id == "strike")) continue;
            var emitter = cue.Id switch
            {
                "strike" => Plane(BoardPose.Origin),
                "thermal_scan" or "target_lock" or "trajectory_lens" or "survey_pulse" or "prospector" => Plane(_rider.Visor),
                "repair_nanites" or "overcharger" or "dynamo" or "relay" or "reclaimer" => Plane(_rider.Pack),
                "blast_lift" or "updraft" or "ghost_descent" => Plane(_rider.Vent),
                "halo_blades" when cue.Follow => RiderPosition,
                _ when shot.Role == SubmoduleRole.Movement => BoardEnd(cue),
                _ when _rider.BothHands => Plane(_rider.SuitEmitter(shot.End)),
                _ => Plane(_rider.Palm(shot.Hand))
            };
            if (!shot.Released) shot.Launch = emitter;
            // A respawn or passage transfer must not drag the trail across the map.
            if (cue.Follow || emitter.DistanceSquaredTo(shot.Mouth)<96*96) shot.Mouth = emitter;
            shot.Released = true;
        }
    }

    private Vector2 BoardEnd(Cue cue)
    {
        float sign = Mathf.Sign((cue.To.X-cue.From.X)*BoardPose.Basis.X.X);
        return Plane(BoardPose * new Vector3((cue.Id=="air_brake" ? 19 : -19)*sign,1,0));
    }

    internal void UpdateEffects(CombatLighting lights, PassageTile passage = null)
    {
        PositionDrops();
        if (_player.CanProcess())
        {
            ResolveEmitters();
            BuildEffects(lights,passage);
        }
        if (_settings.ReducedFlash) return;
        LightBoard(lights);
        LightImpacts(lights);
        LightHostile(lights);
        foreach (var drop in _player.AcidDrops)
            if (drop.Delay <= 0 && drop.Age < .24f)
                lights.Offer(Point(drop.Point), Tint(MineralType.Verdant), 65, 2.8f * (1 - drop.Age / .24f));
        foreach (var shot in _shots)
        {
            var cue = shot.Cue;
            if (cue.Follow && _player.IsDead) continue;
            float fade = 1-Mathf.SmoothStep(cue.Follow ? .68f : .18f,1,(_time-shot.Born)/cue.Lifetime);
            float energy = fade*(cue.Ultimate ? 8.5f : 6.1f);
            if (cue.Miss)
            {
                lights.Offer(Point(shot.Mouth),cue.Tint,47,energy*.32f);
                continue;
            }
            if (cue.Activation)
            {
                float power = cue.Id switch
                {
                    "threat_fade" or "shadow_dash" or "phase_skin" or "ghost_descent" => .19f,
                    "hardlight_shield" or "static_discharge" => .41f,
                    "rocket_kick" or "blast_lift" or "afterburner" or "heat_screen" or "overcharger" => 1.16f,
                    _ => shot.Role == SubmoduleRole.Utility ? .48f : .73f
                };
                var center = cue.Id == "sanctuary" && !cue.Follow ? cue.To : shot.Mouth;
                lights.Offer(Point(center),cue.Tint,72+power*31,energy*power);
                if (IsInstanceValid(cue.Target)) lights.Offer(Point(shot.End),cue.Tint,72,energy*.61f);
                continue;
            }
            switch (cue.Id)
            {
                case "flamethrower": case "prism_beam": case "chain_lightning": case "static_discharge":
                    lights.Offer(Point(shot.Mouth),cue.Tint,86,energy);
                    lights.Offer(Point(shot.End),cue.Tint,100,energy*.92f);
                    // Keep a continuous band of spill under long beams.
                    int spans = Mathf.Clamp(Mathf.CeilToInt(shot.Mouth.DistanceTo(shot.End)/104),1,4);
                    for (int i=1;i<spans;i++)
                        lights.Offer(Point(shot.Mouth.Lerp(shot.End,(float)i/spans)),cue.Tint,102,energy*.74f);
                    break;
                case "ice_lance": case "velocity_cannon": case "acid_spit": case "spore_bloom": case "cinder_mortar":
                    // Follow the same animated point as the projectile artwork.
                    lights.Offer(Point(shot.Crest),cue.Tint,84,energy);
                    float glow = 1-Mathf.SmoothStep(.05f,.2f,_time-shot.Born);
                    if (glow>0) lights.Offer(Point(shot.Mouth),cue.Tint,66,energy*.66f*glow);
                    if (cue.Id != "cinder_mortar" || _time-shot.Born >= SubmoduleCatalog.MortarFlight)
                        lights.Offer(Point(shot.End),cue.Tint,cue.Id=="cinder_mortar" ? cue.Radius+47 : 92,
                            energy*(cue.Id=="cinder_mortar" ? 1.35f : .82f));
                    break;
                case "blast_furnace": case "frost_nova": case "shatter": case "void_rupture": case "burst":
                    lights.Offer(Point(cue.To),cue.Tint,cue.Radius+47,energy*1.35f);
                    break;
                default:
                    lights.Offer(Point(cue.Follow ? shot.Mouth : shot.End),cue.Tint,86,energy*.7f);
                    if (!cue.Follow && !cue.Relayed) lights.Offer(Point(shot.Mouth),cue.Tint,60,energy*.52f);
                    break;
            }
        }
    }

    private void Hull(float amount, string kind)
    {
        for (int i = _hull.Count-1; i >= 0; i--)
            if (_hull[i].Kind == kind)
            {
                if (_time - _hull[i].Born < .25f) amount += _hull[i].Amount;
                _hull.RemoveAt(i);
            }
        _hull.Add((kind,amount,_time));
    }

    // Chill and Judgment can apply without dealing damage.
    private void ShowHealth(EnemyBase enemy)
    {
        _bars.RemoveAll(b => b.Enemy == enemy);
        if (enemy.CurrentHealth > 0 && enemy != _boss)
        {
            float status = Mathf.Max(enemy.SlowRemaining, Mathf.Max(enemy.Marked, enemy.Infected));
            _bars.Add((enemy,_time + Mathf.Max(2.4f,status+.2f)));
        }
    }

    private void OnDamage(EnemyBase enemy, Vector2 point, int amount, int left, int max, MineralType? mineral, bool critical, bool periodic, Vector2 incoming)
    {
        var material = ImpactFor(enemy);
        if (enemy.SlowRemaining > 0 && enemy != _boss)
            material = material with { NumberHeight = material.NumberHeight + 9 };
        AddImpact(enemy,point,incoming,mineral,material,periodic ? .58f : critical || left==0 ? 1.32f : 1,
            lethal:left==0,periodic:periodic);
        ShowHealth(enemy);
        ulong id = enemy.GetInstanceId();
        Color color = Tint(mineral);
        for (int i = _hits.Count - 1; i >= 0; i--)
        {
            var hit = _hits[i];
            if (hit.Id != id) continue;
            if (hit.Sequence == _player.TrickStartSequence && _time - hit.Born < .32f && (hit.Color == color || mineral == null))
            {
                amount += hit.Amount;
                critical |= hit.Critical;
                periodic &= hit.Periodic;
                if (mineral == null) color = hit.Color;
            }
            _hits.RemoveAt(i);
        }
        _hits.Add((id, point, amount, left, color, _time, _player.TrickStartSequence, material, critical, periodic));
    }

    private void Advance(float delta)
    {
        _time += delta;
        for (int i = _bars.Count-1; i >= 0; i--)
            if (_bars[i].Until <= _time || !IsInstanceValid(_bars[i].Enemy)) _bars.RemoveAt(i);
        for (int i = _hull.Count-1; i >= 0; i--)
            if (_time - _hull[i].Born > .8f) _hull.RemoveAt(i);
        for (int i = _captions.Count - 1; i >= 0; i--)
            if (_captions[i].Until <= _time) _captions.RemoveAt(i);
        for (int i = _shots.Count - 1; i >= 0; i--)
            if (_time - _shots[i].Born >= _shots[i].Cue.Lifetime) _shots.RemoveAt(i);
        for (int i = _hits.Count - 1; i >= 0; i--)
            if (_time - _hits[i].Born >= .64f) _hits.RemoveAt(i);
        AgeImpacts(delta);
        if (Visible) QueueRedraw();
    }

    private Vector2 Project(Vector2 p,float z = 6) => _camera.UnprojectPosition(MissionView3D.Point(p,z));
    private static Color Fade(Color c, float alpha) => new(c, Mathf.Clamp(alpha, 0, 1));
    private const float FrontDepth = 16;
    private float _strokeDepth = FrontDepth;
    private Vector3 Point(Vector2 p) => new(p.X,-p.Y,_strokeDepth);
    private void BeginSurface()
    {
        _effects.SurfaceBegin(Mesh.PrimitiveType.Triangles,_effects == _smoke ? _vapor : _paint);
        _effects.SurfaceSetUV2(Vector2.Zero);
        _building = true;
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c, Color color, Color? tip = null)
    {
        if (!_building) BeginSurface();
        _effects.SurfaceSetColor(color);
        _effects.SurfaceAddVertex(a);
        _effects.SurfaceAddVertex(b);
        if (tip.HasValue) _effects.SurfaceSetColor(tip.Value);
        _effects.SurfaceAddVertex(c);
    }

    private void Beam(Vector2 start, Vector2 end, Color color, float width)
    {
        var side = start.DirectionTo(end).Orthogonal() * (width * .5f);
        var ridge = Vector3.Back * width * .5f;
        Vector3 a = Point(start), b = Point(end), l = Point(start-side), r = Point(start+side);
        Face(l,a+ridge,b+ridge,color);
        Face(l,b+ridge,Point(end-side),color);
        Face(r,a+ridge,b+ridge,color.Darkened(.2f));
        Face(r,b+ridge,Point(end+side),color.Darkened(.2f));
    }

    // Share both edge vertices between neighboring sections, even at sharp bends.
    private void Strip(Vector2 a, Vector2 b, Vector2 halfA, Vector2 halfB, Color from, Color to)
    {
        Face(Point(a-halfA), Point(a+halfA), Point(b+halfB), from, to);
        Face(Point(b+halfB), Point(b-halfB), Point(a-halfA), to, from);
    }

    private void Glow(Vector2 a, Vector2 b, Vector2 halfWidth, Color color)
    {
        var edge = Fade(color, 0);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var span = halfWidth * sign;
            Face(Point(a), Point(b), Point(b+span), color, edge);
            Face(Point(b+span), Point(a+span), Point(a), edge, color);
        }
    }

    private void Mote(Vector2 center, float radius, Color color)
    {
        var top = Point(center) + Vector3.Back * radius;
        for (int i = 0; i < 8; i++)
            Face(top,Point(center+Vector2.FromAngle(i*Mathf.Tau/8)*radius),
                Point(center+Vector2.FromAngle((i+1)*Mathf.Tau/8)*radius),i < 4 ? color.Darkened(.22f) : color);
    }

    private void Spike(Vector2 basePoint, Vector2 tip, float halfWidth, Color color)
    {
        if (tip.DistanceSquaredTo(basePoint) < .25f || halfWidth < .1f) return;
        var side = basePoint.DirectionTo(tip).Orthogonal() * halfWidth;
        var ridge = Point(basePoint) + Vector3.Back * halfWidth;
        Face(Point(basePoint-side),Point(tip),ridge,color);
        Face(Point(basePoint+side),Point(tip),ridge,color.Darkened(.25f));
    }

    private void Text(string text, Vector2 pos, int size, Color color)
    {
        var font = GameUi.Italic;
        DrawStringOutline(font, pos.Round(), text, HorizontalAlignment.Left, -1, size, 4, Fade(Ink, color.A));
        DrawString(font, pos.Round(), text, HorizontalAlignment.Left, -1, size, color);
    }

    private void BuildEffects(CombatLighting lights, PassageTile passage)
    {
        _paint.SetShaderParameter("clock",_settings.ReducedMotion || _settings.ReducedFlash ? 0 : _time);
        _paint.SetShaderParameter("dim",_settings.ReducedFlash);
        _effects = _casts;
        _effects.ClearSurfaces();
        _building = false;
        Vector2 rider = RiderPosition;
        DrawBoardTrail(passage);
        DrawMineralEffects();
        DrawMagnetism(lights);
        DrawCausticWake();
        bool visibleRider = !_player.IsDead && _rider.Frame.Visible;
        if (_player.DischargeReady && visibleRider)
        {
            for (int i = 0; i < 3; i++)
            {
                float angle = (_settings.ReducedMotion ? 0 : _time * 4) + i * Mathf.Tau / 3;
                float alpha = _settings.ReducedFlash ? .34f : .68f;
                Lightning(rider + Vector2.FromAngle(angle) * 27, rider + Vector2.FromAngle(angle + .65f) * 27,
                    .39f, Fade(Gold,alpha), Fade(Hot,alpha));
            }
        }
        // Keep the rider visible throughout hit protection, including mid-flip.
        if (visibleRider && _player.ShowShield)
            Shield(rider, ShieldRadius, _player.PrismReady ? Fade(GrindRail.Inlay(MineralType.Lumen),.74f) :
                Fade(Ion, _player.IsGrinding ? .37f : .47f),true);
        else if (visibleRider && _player.InvulnerabilityTimeRemaining > 0)
            Shield(rider, 25, Fade(Ion, .52f*Mathf.SmoothStep(0,.14f,_player.InvulnerabilityTimeRemaining)),true);
        foreach (var shot in _shots)
            if (!_player.IsDead || !shot.Cue.Follow) DrawCast(shot, (_time - shot.Born) / shot.Cue.Lifetime, rider);
        if (_building) _effects.SurfaceEnd();
        _building = false;
        _effects = _debris;
        _effects.ClearSurfaces();
        if (passage != null && !_player.IsDead) DrawPassage(passage,lights);
        DrawTractors();
        DrawHostile();
        DrawImpacts();
        if (_building) _effects.SurfaceEnd();
        DrawSmoke();
    }

    public override void _Draw()
    {
        if (!IsInstanceValid(_camera)) return;
        // A shared falloff at the screen edges keeps the instruments readable
        // over snow and sunlit clouds without a separate background per label.
        var screen = GetViewportRect().Size;
        var shade = new Color(GameUi.Ink,.94f);
        var clear = new Color(GameUi.Ink,0);
        GameUi.Wash(this,new(0,0,screen.X,116),shade,clear,true);
        GameUi.Wash(this,new(0,screen.Y-142,screen.X,82),clear,shade,true);
        DrawRect(new(0,screen.Y-60,screen.X,60),shade);
        DrawHealth();
        if (_player.GetParent() is World world)
        {
            var viewport = GetViewportRect().Size;
            void CacheLabel(MineralPickup pickup, string bonus)
            {
                var center = Project(pickup.GlobalPosition);
                if (center.X < 0 || center.X > viewport.X) return;
                // A deep bowl can put the other reward outside the camera.
                string arrow = center.Y < 0 ? "↑ " : center.Y > viewport.Y ? "↓ " : "";
                var point = new Vector2(Mathf.Clamp(center.X-73,4,viewport.X-150),
                    Mathf.Clamp(center.Y < 120 ? center.Y+16 : center.Y-45,76,viewport.Y-126));
                string label = $"{arrow}2 {pickup.Mineral}{bonus}";
                DrawStringOutline(GameUi.Italic,point+new Vector2(0,15),label,HorizontalAlignment.Center,146,13,4,Ink);
                DrawString(GameUi.Italic,point+new Vector2(0,15),label,HorizontalAlignment.Center,146,13,GameUi.Cyan);
            }
            if (world.ActiveLevel.UpperCache is { } high && world.ActiveLevel.LowerCache is { } low)
            {
                CacheLabel(high," +3 scrap");
                CacheLabel(low,"");
            }
            foreach (var mark in world.ActiveLevel.Marks)
            {
                if (!IsInstanceValid(mark)) continue;
                Vector2 point = Project(mark.GlobalPosition);
                if (point.X < -20 || point.X > viewport.X+20) continue;
                point.Y = Mathf.Max(90,point.Y-(mark is EnemyBase ? 49 : 25));
                DrawStringOutline(GameUi.Italic,new(point.X-35,point.Y-2),world.ActiveLevel.MarkName,
                    HorizontalAlignment.Center,70,13,4,Ink);
                DrawString(GameUi.Italic,new(point.X-35,point.Y-2),world.ActiveLevel.MarkName,
                    HorizontalAlignment.Center,70,13,GameUi.Amber);
                DrawColoredPolygon([point+new Vector2(-6,6),point+new Vector2(6,6),point+new Vector2(0,13)],GameUi.Amber);
            }
            if (float.IsFinite(world.WaveX))
            {
                // The wave catches the board at its current elevation, even far downhill.
                float front = Project(new(world.WaveX,_player.GlobalPosition.Y),0).X;
                if (front > 0)
                {
                    DrawRect(new Rect2(0,0,front,viewport.Y),new Color(GameUi.Warning,.32f));
                    DrawLine(new(front,0),new(front,viewport.Y),GameUi.Warning,5);
                }
            }
        }
        var bounds = GetViewportRect().Size;
        var rider = Project(RiderPosition);
        var meter = _player.IsGrinding || _player.IsManual ? GrindMeter.Bounds(rider,bounds) : default;
        if (_settings.Numbers)
        foreach (var (kind, amount, born) in _hull)
        {
            int line = kind == "block" ? 0 : kind == "hit" ? 1 : 2;
            Color color = line == 0 ? Ion : line == 1 ? Colors.Salmon : Colors.LightGreen;
            string prefix = line == 0 ? "BLOCK " : line == 1 ? "−" : "+";
            string text = $"{prefix}{amount:0.#}";
            float x = rider.X-58;
            if (meter.HasArea())
            {
                x = meter.Position.X-10-GameUi.Italic.GetStringSize(text,fontSize:14).X;
                if (x<5) x = meter.End.X+10;
            }
            float age = _time-born;
            Text(text,new(x,rider.Y-55+16*line-(_settings.ReducedMotion ? 0 : 22*age)),14,Fade(color,(.8f-age)*5));
        }
        // Newest hit gets the nearest line. Stagger slower periodic numbers
        // above it and keep the strip across the top clear for objectives.
        int used = 0;
        for (int i=_hits.Count-1;_settings.Numbers && i>=0 && used<_numberPositions.Length;i--)
        {
            var hit = _hits[i];
            float age = _time - hit.Born;
            Vector2 point = Project(hit.Point);
            if (point.X<0 || point.X>bounds.X || point.Y<0 || point.Y>bounds.Y) continue;
            float alpha = Mathf.Min(1, (.64f - age) * 6);
            var pos = point + new Vector2(5, -hit.Style.NumberHeight - (_settings.ReducedMotion ? 0 : 24*age));
            pos.X = Mathf.Min(pos.X,bounds.X-51);
            pos.Y = Mathf.Clamp(pos.Y,93,bounds.Y-100);
            if (meter.HasArea() && meter.Intersects(new(pos.X,pos.Y-20,49,24)))
            {
                if (meter.Position.Y>=100) pos.Y = meter.Position.Y-7;
                else pos.X = meter.End.X+56<bounds.X ? meter.End.X+7 : meter.Position.X-56;
            }
            for (int j=0;j<used;j++)
            {
                var gap = (pos-_numberPositions[j]).Abs();
                if (gap.X>=49 || gap.Y>=18) continue;
                pos.Y = _numberPositions[j].Y-19;
                if (pos.Y<91) { pos.Y = 93; pos.X -= 50; }
                j = -1;
            }
            if (pos.X<0) continue;
            _numberPositions[used++] = pos;
            Text($"−{hit.Amount}" + (hit.Critical ? "!" : ""), pos, hit.Critical ? 20 : hit.Periodic ? 11 : age < .1f ? 17 : 14,
                Fade(hit.Critical ? Gold : hit.Periodic ? hit.Color : Colors.White, alpha));
        }
        GrindMeter.Draw(this,_camera,_player,RiderPosition,_settings);
        if (_captions.Count == 0) return;
        // The live effect list above the casts can occupy zero to three lines.
        float top = GetParent<Hud>().CastCaptionTop;
        for (int i = 0; i < _captions.Count; i++)
        {
            var caption = _captions[i];
            float alpha = Mathf.Min(1, (caption.Until - _time) * 6);
            float y = top + i * 20;
            DrawCircle(new(19,y+7),4,Fade(GameUi.Ink,alpha),true,-1,true);
            DrawCircle(new(19,y+7),2.5f,Fade(caption.Color,alpha),true,-1,true);
            Text(caption.Text, new Vector2(27, y + 12), 13, Fade(caption.Color.Lerp(Colors.White, .25f), alpha));
        }
    }

    private void DrawCast(Cast cast, float t, Vector2 rider)
    {
        var cue = cast.Cue;
        Vector2 a = cast.Mouth, b = cast.End;
        Vector2 dir = a.DirectionTo(b);
        if (dir == Vector2.Zero) dir = Vector2.Right;
        Vector2 side = dir.Orthogonal();
        float size = cue.Ultimate ? 1.65f : 1;
        float alpha = 1-Mathf.SmoothStep(cue.Follow ? .7f : .46f,1,t);
        if (_settings.ReducedFlash) alpha *= .6f;
        // Keep fading at the normal rate while holding each decorative pose still.
        if (_settings.ReducedMotion) t = .5f;
        Color color = Fade(cue.Tint, alpha), core = Fade(Hot, alpha);
        float radius = cue.Radius;
        if (cue.Activation)
        {
            DrawActivation(cast, rider, t, color);
            return;
        }
        if (cue.Miss && cue.Id != "flamethrower")
        {
            Crescent(a,dir,7+t*8,10,2,Fade(color,alpha*.65f));
            Puff(a,8,color);
            return;
        }
        if (!cue.Relayed && cue.Id is not ("burst" or "strike" or "halo_blades"))
        {
            float flash = alpha*(cue.Follow ? .75f : 1-Mathf.SmoothStep(.07f,.55f,t));
            Puff(a,13*size,Fade(color,flash));
            Stamp(Brush.Flash,a,new Vector2(14,9)*size,Fade(color,flash*.81f),dir.Angle());
            Glint(a,7*size,Fade(core,flash),dir.Angle());
        }
        switch (cue.Id)
        {
            case "strike": case "cut":
                var hook = side*(cue.Id == "strike" ? 21 : 12)*size;
                Sweep(a-dir*6,a.Lerp(b,.48f)+hook,b+dir*10,6*size,color);
                Sweep(a,a.Lerp(b,.48f)+hook*.76f,b+dir*12,2*size,core);
                Crescent(b,dir,6,17,4*size,color);
                break;
            case "flamethrower":
                Flame(a, b, dir, cue.Miss ? .42f : size, cue.Miss ? alpha * .48f : alpha);
                break;
            case "static_discharge": case "chain_lightning":
                // The whole path is live on contact. The hot pulse follows the
                // first bolt into the branches a fraction of a second later.
                float delay = cue.Relayed ? .074f : 0;
                Lightning(a,b,size,color,core,(_time-cast.Born-delay)/.118f);
                if (Crossed(cast.Born+delay))
                    Shed(a+dir*5,dir,Gold,cue.Relayed ? 2 : 5,196);
                if (cue.Id == "static_discharge")
                    for (int i = 0; i < 4; i++)
                    {
                        var arc = dir.Rotated((i-1.5f)*1.13f);
                        Lightning(b+arc*11,b+arc*radius,.48f*size,Fade(color,.8f*alpha),Fade(core,.72f*alpha));
                    }
                break;
            case "prism_beam":
                float phase = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : _time*3;
                float span = Mathf.Min(1,a.DistanceTo(b)/80);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var tint = Fade(sign == 1 ? Ion : new Color("ff7bd7"),alpha);
                    var bend = side*(sign*span*size*(7+4*Mathf.Sin(phase)));
                    float crest = Mathf.PosMod(phase+sign*.27f,1);
                    Stream(a,b,bend,2*size,tint,crest,1.8f*sign,glint:1.32f*size);
                }
                Sweep(a,a.Lerp(b,.5f)+side*(span*5),b,8*size,Fade(color,alpha*.73f),.7f,.4f);
                Stream(a,b,side*(span*2),2.4f*size,core,Mathf.PosMod(phase,1),1.1f);
                break;
            case "ice_lance":
                IceLance(cast,size,t,color);
                break;
            case "velocity_cannon":
                var launch = cast.Launch;
                var slugAxis = launch.DirectionTo(b);
                var bow = slugAxis.Orthogonal()*Mathf.Min(8,launch.DistanceTo(b)*.09f);
                float speed = 1-Mathf.Pow(1-t,4);
                if (Crossed(cast.Born))
                {
                    Shed(launch,slugAxis,Gold,7,244);
                    Smoke(launch,slugAxis*110,Fade(Ash,.67f),16*size,.44f,28);
                }
                Stream(launch,b,bow,4*size,color,speed,drift:a-launch);
                var slug = cast.Crest = Bow(launch,b,bow,speed);
                var breadth = slugAxis.Orthogonal()*(6*size);
                Paint(slug-slugAxis*19,slug,default,breadth,Fade(color,0),core,Brush.Ribbon,0,.66f);
                Paint(slug,slug+slugAxis*14,breadth,default,core,color,Brush.Ribbon,.66f,1);
                for (int i=0;i<3;i++)
                {
                    float u = Mathf.Max(0,speed-i*.22f);
                    var p = WakePoint(launch,b,bow,u,speed,a-launch);
                    Crescent(p,slugAxis,0,(8+i*5)*size,3*size,i==0 ? core : color);
                }
                break;
            case "acid_spit": case "spore_bloom": case "cinder_mortar":
                Lob(cast,radius,size,t,color);
                break;
            case "gravity_well":
                Sweep(a,a.Lerp(b,.55f)+side*29,b,4,Fade(color,alpha*(1-Mathf.SmoothStep(0,.24f,_time-cast.Born))));
                // Start and During can put two overlapping wells beneath a mob.
                // Leave the body visible through their centers.
                Puff(b,26*size,Fade(color,.48f*alpha));
                Mote(b,8*size,Fade(Ink,.63f*alpha));
                for (int arm = 0; arm < 3; arm++)
                {
                    Vector2 last = b, half = default;
                    var tint = Fade(core,.4f*alpha);
                    float turn = arm*2.094f+(_settings.ReducedMotion ? 0 : _time*8);
                    float pull = Mathf.PosMod((_time-cast.Born)*2.3f+arm*.37f,1);
                    for (int j = 1; j <= 32; j++)
                    {
                        float f = j / 32f;
                        var p = b + Vector2.FromAngle(turn+f*4) * (radius * f);
                        var next = last.DirectionTo(p).Orthogonal()*((3.2f-3*f)*size);
                        var rim = Fade(core.Lerp(color,Mathf.SmoothStep(0,.5f,f)),alpha*(1-f*f)*(.45f+.5f*Mathf.SmoothStep(.05f,.4f,f)));
                        Paint(last,p,half*1.4f,next*1.4f,tint,rim,Brush.Ribbon,(j-1f)/32,f,arm*.28f);
                        if (_settings.ReducedMotion && j==17) Glint(p,4*size,core);
                        tint = rim;
                        half = next;
                        last = p;
                    }
                    if (_settings.ReducedMotion) continue;
                    float orbit = .96f-.8f*pull;
                    var axis = Vector2.FromAngle(turn+orbit*4);
                    var grain = b+axis*(radius*orbit);
                    Glint(grain,6*size,Fade(core,alpha*Mathf.Sin(pull*Mathf.Pi)),turn);
                    if (EmitAt(4,arm*.37f))
                        Smoke(grain,-axis*125,Fade(color,.47f*alpha),12*size,.33f,0);
                }
                break;
            case "halo_blades":
                if (!cue.Follow)
                {
                    var tip = a.Lerp(b, 1-Mathf.Pow(1-t,5));
                    Sweep(a,a.Lerp(tip,.5f)+side*10,tip,3,color);
                    Crescent(tip,dir,3,16*size,8*size,color);
                    Crescent(tip,dir,5,15*size,2*size,core);
                    break;
                }
                for (int i = -1; i <= 1; i++)
                {
                    float angle = (_settings.ReducedMotion ? 0 : _time * 7) + i * Mathf.Tau / 3;
                    var outward = Vector2.FromAngle(angle);
                    var blade = a + outward * radius;
                    var axis = -outward.Orthogonal();
                    if (!_settings.ReducedMotion)
                    {
                        const int segments = 12;
                        for (int j=1;j<=segments;j++)
                        {
                            float u = (j-1f)/segments, v = (float)j/segments;
                            var next = Vector2.FromAngle(angle-.91f*v);
                            Paint(a+outward*radius,a+next*radius,outward*(1-u)*5*size,next*(1-v)*5*size,
                                Fade(color,alpha*(1-u)*.81f),Fade(color,alpha*(1-v)*.81f),Brush.Ribbon,u,v,i*.34f);
                            outward = next;
                        }
                    }
                    Crescent(blade,axis,3,16*size,8*size,color);
                    Crescent(blade,axis,5,15*size,2*size,core);
                    if (alpha>.3f && EmitAt(6,i*.37f)) Shed(blade,axis,color,1,124);
                }
                break;
            case "judgment_mark": case "executioner":
                Stream(a,b,side*(cue.Id == "executioner" ? -16 : 13),2,color,t*1.3f,1);
                float lockOn = 1-Mathf.Pow(1-t,3);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 axis = Vector2.FromAngle(i * Mathf.Pi / 2 + (cue.Id == "executioner" ? .785f : 0) + (1-lockOn)*.68f);
                    if (cue.Id=="executioner")
                        Sweep(b+axis*(42-16*lockOn),b+axis.Orthogonal()*13,b-axis*6,4*size,Fade(color,alpha*.8f));
                    else Crescent(b,axis,(36-18*lockOn)*size,12*size,5*size,color);
                }
                break;
            case "burst":
                Erupt(b, radius, t, color, cue.Tint == Colors.SkyBlue);
                break;
            case "void_rupture":
                if (cue.From != cue.To) Sweep(a,a.Lerp(b,.5f)+side*12,b,6,color);
                for (int i=0;i<7;i++)
                {
                    var axis = Vector2.FromAngle(i*Mathf.Tau/7+t);
                    var edge = b+axis*radius*(_settings.ReducedMotion ? 1 : .54f+.46f*Mathf.SmoothStep(0,.29f,t));
                    float width = Mathf.Min(radius*.08f,7)*size;
                    Sweep(edge,b+axis.Rotated(.85f)*radius,b+axis*19,width*1.24f,color);
                    Sweep(edge,b+axis.Rotated(.82f)*radius,b+axis*19,width*.37f,Fade(Ink,alpha*.84f));
                    if (Crossed(cast.Born+.11f))
                        Smoke(edge,-axis*103,Fade(color,.53f*alpha),16*size,.47f,8);
                }
                break;
            case "blast_furnace": case "frost_nova": case "shatter":
                float waveRadius = Erupt(b,radius,t,color,cue.Id != "blast_furnace");
                for (int i=0;i<9;i++)
                {
                    var axis = Vector2.FromAngle(i*2.4f);
                    var p = b+axis*(_settings.ReducedMotion ? radius*.87f : waveRadius-5*size);
                    if (cue.Id!="blast_furnace" && i%2==0 && Crossed(cast.Born+.12f))
                        Shed(p,axis,Glacier,2,156,ice:true);
                    if (cue.Id == "shatter")
                        Lightning(p,p-axis*radius*.29f,.54f,color,core);
                    else if (cue.Id == "blast_furnace")
                        RingFlame(p,axis,size,color,i);
                    else Crescent(p,axis,0,13*size,4*size,core);
                }
                break;
        }
    }

    private void IceLance(Cast cast, float size, float t, Color color)
    {
        var start = cast.Launch;
        var end = cast.End;
        var dir = start.DirectionTo(end);
        var side = dir.Orthogonal();
        float distance = start.DistanceTo(end);
        // The path hits instantly. Send the shard and its light down the
        // release line together, leaving the hand free to finish the trick.
        const float flight = .7f;
        float travel = _settings.ReducedMotion ? 1 : 1-Mathf.Pow(Mathf.Max(0,1-t/flight),2);
        var head = cast.Crest = start.Lerp(end,travel);
        float reach = distance*travel;
        var root = head - dir*Mathf.Min(53,reach*.78f);
        var shoulder = head - dir*Mathf.Min(28,reach*.38f);
        var tip = head + dir*12;
        var edge = side*(size*Mathf.Min(6,reach*.12f)*(1-.62f*t));
        var frost = Fade(new Color("e6ffff"),color.A);
        var blue = Fade(new Color("3c85f6"),color.A);
        // The central ridge divides the lit and shaded facets of one piercing shard.
        for (int s=-1;s<=1;s+=2)
            Stream(start,end,side*(s*Mathf.Min(9,distance*.1f)),2.4f*size,s==1 ? color : blue,travel,s*1.5f,cast.Mouth-start);
        Stamp(Brush.Halo,shoulder,new Vector2(54,17)*size,Fade(color,.5f*color.A),dir.Angle());
        Paint(root,shoulder,default,edge,Fade(blue,.32f*color.A),color,Brush.Crystal,0,.48f);
        Paint(shoulder,tip,edge,default,color,frost,Brush.Crystal,.48f,1);
        Strip(root,shoulder,default,edge*.26f,Fade(frost,0),frost);
        if (_settings.ReducedMotion || distance < 60) return;
        // Invert the easing curve to space the mist along the path, including
        // when the fast first frame spans several samples.
        int samples = Mathf.Clamp(Mathf.CeilToInt(distance/14),4,16);
        for (int i=1;i<samples;i++)
        {
            float u = (float)i/samples;
            float arrival = flight*(1-Mathf.Sqrt(1-u));
            if (!Crossed(cast.Born+arrival*cast.Cue.Lifetime)) continue;
            var p = start.Lerp(end,u)+side*(3*Mathf.Sin(i*2.4f));
            Smoke(p,dir*46,Fade(Glacier,.42f*color.A),(14+i%4)*size,.39f,11);
            if (i%3==1) Shed(p,dir,Glacier,1,143,ice:true);
        }
        for (int i=0; i<6; i++)
        {
            float sign = i%2==0 ? 1 : -1;
            var p = root.Lerp(shoulder,.18f+i*.14f) + side*(sign*(4+t*(12+i)));
            Crystal(p,dir.Rotated(-sign*t*.52f),6+i,size*1.6f,color);
        }
    }

    private void Flame(Vector2 start, Vector2 end, Vector2 dir, float size, float alpha)
    {
        float time = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : _time;
        Vector2 side = dir.Orthogonal();
        float distance = start.DistanceTo(end);
        float range = Mathf.Max(8, distance);
        float width = Mathf.Min(33,range*.18f)*size;
        float scale = Mathf.Max(.62f,range/150);
        int steps = Mathf.Clamp(Mathf.CeilToInt(range/7),20,42);
        Puff(start,13*size,Fade(Gold,alpha*.62f));
        // Draw the cooler outer tongues first. Each tapers and curls upward as it cools.
        for (int i=6; i>=0; i--)
        {
            float spread = ((i+1)/2) * (i%2 == 0 ? 1 : -1) / 3f;
            float heat = 1-Mathf.Abs(spread);
            float phase = i*4.7f-time*14;
            float reach = range*(.76f+.21f*heat+.075f*Mathf.Sin(phase*.63f));
            var last = start + side*(spread*.55f*size);
            var half = side*(.87f*size);
            var tint = Fade(Hot,alpha);
            var outer = new Color("e5350a").Lerp(Gold,heat*heat);
            // The outer jets separate into rising curls. Leave pockets of air
            // between them and soften the edge of the hot central ribbon.
            for (int j=1; j<=steps; j++)
            {
                float u = (float)j/steps;
                float wave = Mathf.Sin(phase+12*u) + .37f*Mathf.Sin(phase*1.45f+21*u);
                float swirl = .33f*wave+.17f*Mathf.Sin(phase+8*u);
                var p = start + dir*(reach*u) + side*(spread*(2*size+width*u*1.24f) + width*u*swirl)
                    + Vector2.Up*(width*(.5f+.9f*(1-heat))*u*u*u);
                // The central jet lands on the lit target even when the outer flames curl away.
                if (i == 0) p = p.Lerp(start.Lerp(end,u),Mathf.SmoothStep(.59f,1,u));
                float r = (1.6f*size+width*(.11f+.05f*heat)*(1+.48f*wave))*Mathf.Sin((.08f+.92f*u)*Mathf.Pi);
                var next = side*r;
                var fire = outer.Lerp(Hot,heat*heat*(1-Mathf.SmoothStep(.14f,.74f,u)));
                fire.A = alpha*(.63f+.33f*heat)*(1-Mathf.SmoothStep(i == 0 ? .87f : .65f,1,u));
                if (i<3)
                    Glow(last,p,(half+next)*1.34f,Fade(fire,fire.A*.32f));
                Paint(last,p,half*1.85f,next*1.85f,tint,fire,Brush.Fire,(j-1f)/steps*scale,u*scale,i*.31f);
                last = p;
                half = next;
                tint = fire;
            }
            if (i>2 && alpha>.23f && EmitAt(6,i*.618f))
            {
                var exhaust = (dir+side*spread*.39f).Normalized();
                Smoke(last,exhaust*95+Vector2.Up*33,Fade(Soot,alpha*.74f),Mathf.Min(21,width*.95f),.57f,46,true);
                if (size>=1) Shed(last,exhaust,Gold,1,182);
            }
        }
    }

    private void Lightning(Vector2 a, Vector2 b, float size, Color color, Color core, float travel = -1)
    {
        var dir = a.DirectionTo(b);
        var normal = dir.Orthogonal();
        float phase = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : Mathf.Floor(_time * 12);
        float distance = a.DistanceTo(b);
        int steps = Mathf.Clamp((int)(distance / 10), 3, 24);
        float amplitude = Mathf.Min(10,distance*.14f);
        bool pulse = travel is >=0 and <1 && !_settings.ReducedMotion && !_settings.ReducedFlash;
        var width = normal*size;
        Vector2 last = a;
        for (int i = 1; i <= steps; i++)
        {
            float wave = Mathf.Sin(i*2.53f+phase*2.1f);
            var p = i == steps ? b : a.Lerp(b,(i+.3f*Mathf.Cos(i*4.8f+phase))/steps)
                + normal*(amplitude*(.64f*wave+.63f*Mathf.Sin(i*1.13f-phase)));
            var next = normal*(size*(i==steps ? .28f : 1.7f+Mathf.Abs(wave)));
            Glow(last,p,normal*8*size,Fade(color,color.A*.34f));
            Paint(last,p,width*1.4f,next*1.4f,color,color,Brush.Ribbon,(i-1f)/steps,(float)i/steps);
            Strip(last,p,width*.47f,next*.47f,core,core);
            if (pulse && i==1+(int)(travel*steps))
            {
                var head = last.Lerp(p,travel*steps-(i-1));
                Puff(head,18*size,color);
                Glint(head,9*size,core,last.AngleToPoint(p));
            }
            if (distance > 65 && i%5 == 3 && i+2 < steps)
            {
                var branch = normal*(i%2 == 0 ? 1 : -1);
                var elbow = p + dir*11 + branch*(11+5*wave);
                Strip(p,elbow,next*.64f,next*.31f,core,color);
                Strip(elbow,elbow+dir*17+branch*4,next*.31f,Vector2.Zero,color,Fade(color,0));
            }
            width = next;
            last = p;
        }
    }

    private float Erupt(Vector2 center, float radius, float t, Color color, bool ice)
    {
        // Keep the center open around Ren. The luminous edge decelerates at the
        // attack radius; only the small embers and ice chips travel beyond it.
        float progress = _settings.ReducedMotion ? 1 : 1 - (1-t)*(1-t)*(1-t);
        float rim = Mathf.Lerp(Mathf.Min(29,radius*.8f),radius,progress);
        float band = Mathf.Min(18,rim*.33f)*(1-.55f*t);
        var glow = Fade(color,color.A*.74f);
        var clear = Fade(color,0);
        var core = color.Lerp(ice ? Colors.White : Hot,.68f);
        core.A = color.A;
        int segments = radius > 115 ? 64 : 40;
        float repeat = Mathf.Clamp(Mathf.Ceil(radius/21),2,10);
        var axis = Vector2.Right;
        for (int i=0; i<segments; i++)
        {
            var next = Vector2.FromAngle((i+1)*Mathf.Tau/segments);
            var a = center + axis*rim;
            var b = center + next*rim;
            var left = axis*(band*.5f);
            var right = next*(band*.5f);
            Paint(a-left,b-right,left,right,glow,glow,Brush.Wave,i*repeat/segments,(i+1)*repeat/segments);
            if (i%8 != 0)
                Beam(a,b,i%8 < 3 ? core : color,2.2f-1.2f*t);
            axis = next;
        }
        if (_settings.ReducedMotion) return rim;
        int count = radius > 115 ? 26 : 16;
        for (int i = 0; i < count; i++)
        {
            float spread = .5f+.5f*Mathf.Sin(i*17.3f);
            var dir = Vector2.FromAngle(i*Mathf.Tau/count+.13f*spread);
            float lead = (5+spread*18)*progress;
            var tip = center + dir*(rim+lead);
            float width = (ice ? 4 : 1.8f)*(.6f+.6f*spread)*(1-t);
            var tail = tip - dir*(band+lead*.8f)*(1-t);
            var side = dir.Orthogonal()*width;
            if (i%4==0 && t<.77f && EmitAt(3,i*.1545f))
            {
                var mist = ice ? new Color("b6e6ff") : Ash.Lerp(color,.19f);
                Smoke(center+dir*rim,dir*69+Vector2.Up*21,Fade(mist,color.A*.51f),
                    11+spread*5,.44f,ice ? 8 : 26,!ice && color.R>color.B);
            }
            if (ice) Paint(tail,tip,side,default,glow,core,Brush.Crystal);
            else
            {
                Face(Point(tail-side),Point(tail+side),Point(tip),clear,core);
                Mote(tip+dir*(4*t),width,color);
            }
        }
        return rim;
    }
}
