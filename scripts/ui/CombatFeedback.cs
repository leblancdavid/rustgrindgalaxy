using Godot;
using System.Collections.Generic;
using Cue = PlayerController.AttackCue;

// Batch attacks in world space. Readouts and gauges use the HUD.
public partial class CombatFeedback : Node2D
{
    private Camera3D _camera;
    private readonly ImmediateMesh _effects = new();
    private readonly StandardMaterial3D _paint = new()
    {
        VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled, Transparency = BaseMaterial3D.TransparencyEnum.Alpha
    };
    private bool _building;
    private PlayerController _player;
    internal Vector2 RiderPosition { get; set; }
    private readonly List<(Cue Cue, float Born)> _shots = new();
    private readonly List<(ulong Id, Vector2 Point, int Amount, int Left, Color Color, float Born, uint Sequence, Impact Style, bool Critical, bool Periodic)> _hits = new();
    private readonly List<(EnemyBase Enemy, float Until)> _bars = new();
    private readonly List<(string Kind, float Amount, float Born)> _hull = new();
    private GameSettings _settings;
    private CombatDroneEnemy _boss;
    private float _time;
    private readonly List<(string Id, bool Ultimate, string Text, Color Color, float Until)> _captions = new();
    private static readonly Color Ink = new("13101f"), Hot = new("fff9ce");

    public void Initialize(Camera3D camera, PlayerController player)
    {
        _camera = camera;
        camera.GetParent().AddChild(new MeshInstance3D { Name = "AttackGeometry", Mesh = _effects });
        _player = player;
        _settings = GetNode<GameState>("/root/GameState").Settings;
        _boss = player.GetParentOrNull<World>()?.ActiveLevel.Boss;
        player.HullFeedback += Hull;
        _contact = player.GetNode<Marker2D>("BoardContact");
        player.AttackShown += OnCast;
        player.DamageDealt += OnDamage;
    }

    public override void _ExitTree()
    {
        if (_player == null) return;
        _player.AttackShown -= OnCast;
        _player.DamageDealt -= OnDamage;
        _player.HullFeedback -= Hull;
    }

    private static Color Tint(MineralType? mineral) => mineral switch
    {
        MineralType.Cinder => new("ff6425"), MineralType.Verdant => new("9bed39"),
        MineralType.Azure => new("52dfff"), MineralType.Solar => new("ffcc23"),
        MineralType.Lumen => new("fff2ae"), MineralType.Umbra => new("bd70ff"), _ => Colors.White
    };

    private void OnCast(Cue cue)
    {
        if (cue.Id != "burst")
        {
            var active = SubmoduleCatalog.Active(cue.Id);
            cue = cue with { Tint = Tint(active.Mineral) };
            string text = (cue.Ultimate ? "ULT  /  " : "") + active.Name + (cue.Miss ? "   ·   No target" : "");
            var caption = (cue.Id, cue.Ultimate, text, cue.Miss ? new Color("c1c6d2") : cue.Tint, _time + .88f);
            int index = _captions.FindIndex(c => c.Id == cue.Id && c.Ultimate == cue.Ultimate);
            if (index >= 0) _captions[index] = caption;
            else _captions.Add(caption);
            if (_captions.Count > 3) _captions.RemoveAt(0);
        }
        // Refresh tracking attacks instead of leaving a stack of cones behind the rider.
        if (cue.Follow || cue.Miss)
            for (int i = _shots.Count - 1; i >= 0; i--)
                if (_shots[i].Cue.Id == cue.Id && _shots[i].Cue.Ultimate == cue.Ultimate &&
                    _shots[i].Cue.Activation == cue.Activation &&
                    (_shots[i].Cue.Miss || !cue.Miss && _shots[i].Cue.Follow)) _shots.RemoveAt(i);
        _shots.Add((cue, _time));
    }

    // Use the same endpoints and lifetime as the drawn cast. Continuous attacks
    // refresh one cue, so their light stays steady while the rider moves.
    internal void UpdateEffects(float delta, CombatLighting lights)
    {
        if (_player.CanProcess()) Advance(delta);
        if (_settings.ReducedFlash) return;
        foreach (var (cue,born) in _shots)
        {
            if (cue.Miss || cue.Activation || (cue.Follow && _player.IsDead)) continue;
            float fade = 1-Mathf.SmoothStep(.18f,1,(_time-born)/cue.Lifetime);
            float energy = fade*(cue.Ultimate ? 5 : 3.4f);
            var origin = cue.Follow ? RiderPosition : cue.From;
            switch (cue.Id)
            {
                case "flamethrower": case "prism_beam": case "ice_lance": case "velocity_cannon":
                    var mouth = origin + (cue.To-origin).LimitLength(24);
                    lights.Offer(Point(mouth),cue.Tint,84,energy);
                    lights.Offer(Point(cue.To),cue.Tint,100,energy*.8f);
                    break;
                case "chain_lightning": case "static_discharge":
                    lights.Offer(Point(cue.To),cue.Tint,87,energy);
                    break;
                case "blast_furnace": case "frost_nova": case "shatter": case "void_rupture": case "burst": case "cinder_mortar":
                    lights.Offer(Point(cue.To),cue.Tint,cue.Radius+47,energy*1.35f);
                    break;
            }
        }
    }

    private void Hull(float amount, string kind)
    {
        if (kind == "hit") _settings.Rumble();
        for (int i = _hull.Count-1; i >= 0; i--)
            if (_hull[i].Kind == kind)
            {
                if (_time - _hull[i].Born < .25f) amount += _hull[i].Amount;
                _hull.RemoveAt(i);
            }
        _hull.Add((kind,amount,_time));
    }

    private void OnDamage(EnemyBase enemy, Vector2 point, int amount, int left, int max, MineralType? mineral, bool critical, bool periodic)
    {
        _bars.RemoveAll(b => b.Enemy == enemy);
        if (left > 0 && enemy != _boss) _bars.Add((enemy,_time + 2.4f));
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
        _hits.Add((id, point, amount, left, color, _time, _player.TrickStartSequence, ImpactFor(enemy), critical, periodic));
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
        BuildEffects();
        QueueRedraw();
    }

    private Vector2 Project(Vector2 p) => _camera.UnprojectPosition(new Vector3(p.X, -p.Y, 6));
    private static Color Fade(Color c, float alpha) => new(c, Mathf.Clamp(alpha, 0, 1));
    private static Vector3 Point(Vector2 p) => new(p.X,-p.Y,16);
    private void Face(Vector3 a, Vector3 b, Vector3 c, Color color, Color? tip = null)
    {
        if (!_building)
        {
            _effects.SurfaceBegin(Mesh.PrimitiveType.Triangles,_paint);
            _building = true;
        }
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

    private void Glow(Vector2 a, Vector2 b, Vector2 halfWidth, Color color, bool caps = true)
    {
        var edge = Fade(color, 0);
        var falloff = caps ? a.DirectionTo(b) * halfWidth.Length() : Vector2.Zero;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var span = halfWidth * sign;
            Face(Point(a), Point(b), Point(b+span), color, edge);
            Face(Point(b+span), Point(a+span), Point(a), edge, color);
            if (!caps) continue;
            Face(Point(a+span), Point(a-falloff), Point(a), edge, color);
            Face(Point(b+span), Point(b+falloff), Point(b), edge, color);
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
        var font = GameUi.Display;
        DrawStringOutline(font, pos.Round(), text, HorizontalAlignment.Left, -1, size, 4, Fade(Ink, color.A));
        DrawString(font, pos.Round(), text, HorizontalAlignment.Left, -1, size, color);
    }

    private void BuildEffects()
    {
        _effects.ClearSurfaces();
        _building = false;
        Vector2 rider = RiderPosition;
        DrawBoardTrail();
        if (_player.DischargeReady && !_player.IsDead)
        {
            for (int i = 0; i < 3; i++)
            {
                float angle = (_settings.ReducedMotion ? 0 : _time * 4) + i * Mathf.Tau / 3;
                Lightning(rider + Vector2.FromAngle(angle) * 26, rider + Vector2.FromAngle(angle + 1) * 26,
                    .54f, Tint(MineralType.Solar), _settings.ReducedFlash ? Gold : Hot);
            }
        }
        // Keep the rider visible throughout hit protection, including mid-flip.
        if (!_player.IsDead && (_player.Barrier > 0 || _player.TrickArmor > 0 || _player.Evading || _player.OverclockImmune))
            Shield(rider, _settings.ReducedMotion ? 25 : 25 + Mathf.Sin(_time * 6), Fade(Ion, .8f));
        else if (!_player.IsDead && _player.InvulnerabilityTimeRemaining > 0)
            Shield(rider, 25, Fade(Ion, .7f*Mathf.SmoothStep(0,.14f,_player.InvulnerabilityTimeRemaining)));
        foreach (var (cue, born) in _shots)
            if (!_player.IsDead || !cue.Follow) DrawCast(cue, (_time - born) / cue.Lifetime, rider);

        foreach (var hit in _hits)
            DrawImpact(hit.Point, hit.Style, hit.Born, hit.Left == 0);
        if (_building) _effects.SurfaceEnd();
    }

    public override void _Draw()
    {
        if (!IsInstanceValid(_camera)) return;
        DrawHealth();
        if (_settings.Numbers)
        foreach (var (kind, amount, born) in _hull)
        {
            int line = kind == "block" ? 0 : kind == "hit" ? 1 : 2;
            Color color = line == 0 ? Ion : line == 1 ? Colors.Salmon : Colors.LightGreen;
            string prefix = line == 0 ? "BLOCK " : line == 1 ? "−" : "+";
            Text($"{prefix}{amount:0.#}", Project(RiderPosition) + new Vector2(_player.IsGrinding ? -110 : -58,-55 + 16*line - 22*(_time-born)),
                14, Fade(color, (.8f - (_time-born))*5));
        }
        if (_settings.Numbers)
        foreach (var hit in _hits)
        {
            float age = _time - hit.Born;
            Vector2 point = Project(hit.Point);
            float alpha = Mathf.Min(1, (.64f - age) * 6);
            var pos = point + new Vector2(5, -hit.Style.NumberHeight - 24 * age);
            pos.Y = Mathf.Max(16, pos.Y);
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
            float width = GameUi.Display.GetStringSize(caption.Text,fontSize:13).X + 20;
            DrawRect(new Rect2(15,y-2,width,18),Fade(Ink,.68f*alpha));
            DrawRect(new Rect2(16, y, 3, 14), Fade(caption.Color, alpha));
            Text(caption.Text, new Vector2(27, y + 12), 13, Fade(caption.Color.Lerp(Colors.White, .25f), alpha));
        }
    }

    private void DrawCast(Cue cue, float t, Vector2 rider)
    {
        Vector2 a = cue.Follow ? rider : cue.From;
        Vector2 b = cue.To;
        Vector2 dir = a.DirectionTo(b);
        if (dir == Vector2.Zero) dir = Vector2.Right;
        Vector2 side = dir.Orthogonal();
        float size = cue.Ultimate ? 1.65f : 1;
        float alpha = Mathf.Min(1, (1 - t) * 2.6f);
        if (_settings.ReducedFlash) alpha *= .6f;
        // Keep fading at the normal rate while holding each decorative pose still.
        if (_settings.ReducedMotion) t = .5f;
        Color color = Fade(cue.Tint, alpha), core = Fade(Hot, alpha);
        float radius = cue.Radius;
        if (cue.Activation)
        {
            DrawActivation(cue, rider, t, color);
            return;
        }
        if (cue.Miss && cue.Id != "flamethrower")
        {
            ArcSegments(a, 18 + t * 13, 4, .5f, Fade(color, alpha * .6f), 2);
            return;
        }
        switch (cue.Id)
        {
            case "flamethrower":
                Flame(a, b, dir, cue.Miss ? .42f : size, cue.Miss ? alpha * .48f : alpha);
                break;
            case "static_discharge": case "chain_lightning":
                Lightning(a, b, size, color, core);
                if (cue.Id == "static_discharge")
                    for (int i = 0; i < 5; i++)
                        Lightning(b, b + Vector2.FromAngle(i * 1.26f + .6f) * radius, .6f * size, color, core);
                break;
            case "prism_beam":
                var lens = a + dir * Mathf.Min(10, a.DistanceTo(b)*.25f);
                var split = lens.Lerp(b,.29f);
                Glow(lens,b,side*13*size,Fade(color,alpha*.39f));
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var ray = split + side * (sign*6*size);
                    var tint = Fade(sign == 1 ? Ion : new Color("ff7bd7"),alpha);
                    var width = side * size;
                    Strip(lens,ray,Vector2.Zero,width,core,tint);
                    Strip(ray,b,width,Vector2.Zero,tint,core);
                }
                Strip(lens,b,side*3.4f*size,side*size,color,core);
                Strip(lens,b,side*1.5f*size,Vector2.Zero,Fade(Colors.White,alpha),core);
                Mote(lens,3.8f*size,core);
                break;
            case "ice_lance":
                IceLance(a,b,dir,size,t,color);
                break;
            case "velocity_cannon":
                var muzzle = a + dir * Mathf.Min(12,a.DistanceTo(b)*.35f);
                var tip = b + dir * 12;
                Glow(muzzle,tip,side*13*size,Fade(color,.47f*alpha));
                Strip(muzzle,tip,side*4*size,Vector2.Zero,color,core);
                Strip(muzzle,tip,side*1.7f*size,Vector2.Zero,core,core);
                for (int i = -1; i <= 1; i += 2)
                {
                    var offset = side * (i*9*size);
                    Strip(muzzle+offset,tip+offset,side*size,Vector2.Zero,color,Fade(color,0));
                    var streak = muzzle.Lerp(tip,.14f+.56f*t)+offset;
                    Spike(streak,streak+dir*26,2*size,core);
                }
                break;
            case "acid_spit": case "spore_bloom": case "cinder_mortar":
                for (int i = 0; i < 14; i++)
                {
                    float u = i / 14f;
                    float arc = cue.Id == "cinder_mortar" ? 52 : 17;
                    Vector2 drop = a.Lerp(b, u) + Vector2.Up * (4 * u * (1 - u) * arc);
                    Mote(drop, size * (1 + 3 * u), color);
                }
                if (cue.Id == "cinder_mortar") Erupt(b, radius, t, color, false);
                else
                    for (int i = 0; i < 9; i++)
                    {
                        var splash = b + Vector2.FromAngle(i * 2.4f) * (6 + t * (20 + i));
                        Mote(splash, (i % 3 + 2) * size, color);
                        Mote(splash + Vector2.Up, 1, core);
                        if (cue.Id == "spore_bloom") Beam(b, splash, color, 1.5f);
                    }
                break;
            case "caustic_wake":
                float drift = _settings.ReducedMotion ? 0 : _time;
                for (int i = -4; i <= 4; i++)
                {
                    var drop = b + new Vector2(i * radius * .23f, 3 * Mathf.Sin(i * 5 + drift * 7));
                    Mote(drop, size * (8 - Mathf.Abs(i)), Fade(color, .62f * alpha));
                    Mote(drop + Vector2.Up * (4 + 15 * Mathf.PosMod(i * .37f + drift * 2, 1)), 2, core);
                }
                break;
            case "gravity_well":
                Mote(b, 13 * size, Fade(Ink, alpha));
                for (int arm = 0; arm < 3; arm++)
                {
                    Vector2 last = b;
                    for (int j = 1; j <= 16; j++)
                    {
                        float f = j / 16f;
                        var p = b + Vector2.FromAngle(arm * 2.094f + f * 4 + (_settings.ReducedMotion ? 0 : _time * 8)) * (radius * f);
                        Beam(last, p, color, (5 - f * 4) * size);
                        last = p;
                    }
                }
                break;
            case "halo_blades":
                for (int i = -1; i <= 1; i++)
                {
                    float angle = (_settings.ReducedMotion ? 0 : _time * 7) + i * Mathf.Tau / 3;
                    var outward = Vector2.FromAngle(angle);
                    var blade = cue.Follow ? a + outward * radius : a.Lerp(b, .83f) + side * i * 24;
                    var axis = cue.Follow ? -outward.Orthogonal() : dir;
                    if (cue.Follow && !_settings.ReducedMotion)
                    {
                        for (int j = 1; j <= 7; j++)
                        {
                            var next = Vector2.FromAngle(angle - j * .13f);
                            Strip(a + outward*radius, a + next*radius, outward*(8-j)*size*.5f, next*(7-j)*size*.5f,
                                Fade(color,alpha*(8-j)*.085f), Fade(color,alpha*(7-j)*.085f));
                            outward = next;
                        }
                    }
                    Spike(blade - axis * 17 * size, blade + axis * 17 * size, 6 * size, color);
                    Spike(blade - axis * 14 * size, blade + axis * 9 * size, 2 * size, Fade(Colors.White, alpha));
                    if (!cue.Follow) Beam(a, blade, color, 2);
                }
                break;
            case "judgment_mark": case "executioner":
                Beam(a, b, Fade(color, alpha * .55f), 2);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 axis = Vector2.FromAngle(i * Mathf.Pi / 2 + (cue.Id == "executioner" ? .785f : 0));
                    Spike(b + axis * (38 - 19 * t) * size, b + axis * (cue.Id == "executioner" ? -8 : 10), 5 * size, color);
                }
                break;
            case "burst":
                Erupt(a, radius, t, color, false);
                break;
            default:
                Erupt(b, radius, t, color, cue.Id is "frost_nova" or "shatter");
                break;
        }
    }

    private void IceLance(Vector2 start, Vector2 end, Vector2 dir, float size, float t, Color color)
    {
        var side = dir.Orthogonal();
        float distance = start.DistanceTo(end);
        var root = start + dir*Mathf.Min(12,distance*.35f);
        var shoulder = end - dir*Mathf.Min(28,distance*.38f);
        var tip = end + dir*12;
        var edge = side*(size*Mathf.Min(8,distance*.12f)*(1-.45f*t));
        var frost = Fade(new Color("e6ffff"),color.A);
        var blue = Fade(new Color("3c85f6"),color.A);
        // The central ridge divides the lit and shaded facets of one piercing shard.
        Glow(root,tip,side*15*size,Fade(color,.42f*color.A));
        Face(Point(shoulder+edge),Point(shoulder),Point(root),color,Fade(color,.2f*color.A));
        Face(Point(shoulder-edge),Point(shoulder),Point(root),blue,Fade(blue,.2f*color.A));
        Face(Point(shoulder+edge),Point(shoulder),Point(tip),frost,color);
        Face(Point(shoulder-edge),Point(shoulder),Point(tip),color,blue);
        Strip(root,shoulder,side*size,edge*.26f,frost,frost);
        if (_settings.ReducedMotion || distance < 60) return;
        for (int i=0; i<6; i++)
        {
            var p = root.Lerp(shoulder,.18f+i*.14f) + side*((i%2 == 0 ? 1 : -1)*(4+t*(12+i)));
            Spike(p,p+dir*(6+i),size*1.6f,color);
            Spike(p,p-dir*4,size*1.6f,frost);
        }
    }

    private void Flame(Vector2 start, Vector2 end, Vector2 dir, float size, float alpha)
    {
        float time = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : _time;
        Vector2 side = dir.Orthogonal();
        float distance = start.DistanceTo(end);
        float offset = Mathf.Min(11, distance*.35f);
        var mouth = start + dir*offset;
        float range = Mathf.Max(8, distance-offset);
        float width = Mathf.Min(33,range*.18f)*size;
        Glow(mouth,end,side*width,Fade(Ember,alpha*.31f));
        // Draw the cooler outer tongues first. Each tapers and curls upward as it cools.
        for (int i=6; i>=0; i--)
        {
            float spread = ((i+1)/2) * (i%2 == 0 ? 1 : -1) / 3f;
            float heat = 1-Mathf.Abs(spread);
            float phase = i*4.7f-time*14;
            float reach = range*(.76f+.21f*heat+.075f*Mathf.Sin(phase*.63f));
            var last = mouth + side*(spread*3*size);
            var half = side*(2*size);
            var tint = Fade(Hot,alpha);
            var outer = new Color("e5350a").Lerp(Gold,heat*heat);
            for (int j=1; j<=16; j++)
            {
                float u = j/16f;
                float wave = Mathf.Sin(phase+17*u) + .42f*Mathf.Sin(phase*1.45f+29*u);
                var p = mouth + dir*(reach*u) + side*(spread*(3*size+width*u) + .35f*width*u*wave)
                    + Vector2.Up*(width*.43f*u*u);
                // The central jet lands on the lit target even when the outer flames curl away.
                if (i == 0) p = p.Lerp(mouth.Lerp(end,u),Mathf.SmoothStep(.6f,1,u));
                float r = (2*size+width*.22f*(1+.51f*wave))*Mathf.Sin((.08f+.92f*u)*Mathf.Pi);
                var next = side*r;
                var fire = outer.Lerp(Hot,heat*heat*(1-Mathf.SmoothStep(.14f,.74f,u)));
                fire.A = alpha*(.71f+.23f*heat)*(1-Mathf.SmoothStep(i == 0 ? .87f : .63f,1,u));
                Strip(last,p,half,next,tint,fire);
                last = p;
                half = next;
                tint = fire;
            }
            float age = Mathf.PosMod(i*.43f+time*2.7f,1);
            var spark = last + (dir*.36f+Vector2.Up*.62f)*width*age;
            Spike(spark,spark-dir*(4+6*age),1.4f*size,Fade(Gold,alpha*(1-age)));
            Mote(spark,(2-age)*size,Fade(Hot,alpha*(1-age)));
        }
    }

    private void Lightning(Vector2 a, Vector2 b, float size, Color color, Color core)
    {
        var dir = a.DirectionTo(b);
        var normal = dir.Orthogonal();
        float phase = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : Mathf.Floor(_time * 12);
        float distance = a.DistanceTo(b);
        int steps = Mathf.Clamp((int)(distance / 10), 3, 24);
        float amplitude = Mathf.Min(10,distance*.14f);
        var width = normal*size;
        Vector2 last = a;
        for (int i = 1; i <= steps; i++)
        {
            float wave = Mathf.Sin(i*2.53f+phase*2.1f);
            var p = i == steps ? b : a.Lerp(b,(i+.3f*Mathf.Cos(i*4.8f+phase))/steps)
                + normal*(amplitude*(.64f*wave+.63f*Mathf.Sin(i*1.13f-phase)));
            var next = normal*(size*(1.7f+Mathf.Abs(wave)));
            Glow(last,p,normal*8*size,Fade(color,color.A*.34f),caps:false);
            Strip(last,p,width,next,color,color);
            Strip(last,p,width*.47f,next*.47f,core,core);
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

    private void Erupt(Vector2 center, float radius, float t, Color color, bool ice)
    {
        // Keep the center open around Ren. The luminous edge decelerates at the
        // attack radius; only the small embers and ice chips travel beyond it.
        float progress = _settings.ReducedMotion ? 1 : 1 - (1-t)*(1-t)*(1-t);
        float rim = Mathf.Lerp(Mathf.Min(29,radius*.8f),radius,progress);
        float band = Mathf.Min(18,rim*.33f)*(1-.55f*t);
        var glow = Fade(color,color.A*.61f);
        var clear = Fade(color,0);
        var core = color.Lerp(ice ? Colors.White : Hot,.68f);
        core.A = color.A;
        int segments = radius > 115 ? 64 : 40;
        var axis = Vector2.Right;
        for (int i=0; i<segments; i++)
        {
            var next = Vector2.FromAngle((i+1)*Mathf.Tau/segments);
            var a = center + axis*rim;
            var b = center + next*rim;
            var c = Point(b-next*band);
            var d = Point(a-axis*band);
            Face(Point(a),Point(b),c,glow,clear);
            Face(c,d,Point(a),clear,glow);
            if (i%8 != 0)
                Beam(a,b,i%8 < 3 ? core : color,2.2f-1.2f*t);
            axis = next;
        }
        if (_settings.ReducedMotion) return;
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
            Face(Point(tail-side),Point(tail+side),Point(tip),ice ? glow : clear,core);
            if (ice) Spike(tail,tip,width*.45f,core);
            else Mote(tip+dir*(4*t),width,color);
        }
    }
}
