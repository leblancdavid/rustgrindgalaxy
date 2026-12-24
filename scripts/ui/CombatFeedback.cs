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

    public override void _Process(double delta)
    {
        if (!_player.CanProcess()) return;
        _time += (float)delta;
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
    private void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        if (!_building)
        {
            _effects.SurfaceBegin(Mesh.PrimitiveType.Triangles,_paint);
            _building = true;
        }
        _effects.SurfaceSetColor(color);
        _effects.SurfaceAddVertex(a);
        _effects.SurfaceAddVertex(b);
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
        Vector2 rider = _player.RiderCenter;
        DrawBoardTrail();
        if (_player.DischargeReady && !_player.IsDead)
        {
            for (int i = 0; i < 3; i++)
            {
                float angle = _time * 4 + i * Mathf.Tau / 3;
                Lightning(rider + Vector2.FromAngle(angle) * 26, rider + Vector2.FromAngle(angle + 1) * 26,
                    .54f, Tint(MineralType.Solar), Hot);
            }
        }
        if (!_player.IsDead && (_player.Barrier > 0 || _player.TrickArmor > 0 || _player.Evading || _player.OverclockImmune))
            Shield(rider, 25 + Mathf.Sin(_time * 6), Fade(Ion, .8f));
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
            Text($"{prefix}{amount:0.#}", Project(_player.RiderCenter) + new Vector2(_player.IsGrinding ? -110 : -58,-55 + 16*line - 22*(_time-born)),
                14, Fade(color, (.8f - (_time-born))*5));
        }
        if (_settings.Numbers)
        foreach (var hit in _hits)
        {
            float age = _time - hit.Born;
            Vector2 point = Project(hit.Point);
            float alpha = Mathf.Min(1, (.64f - age) * 6);
            var pos = point + new Vector2(5, -30 - 24 * age);
            pos.Y = Mathf.Max(16, pos.Y);
            Text($"−{hit.Amount}" + (hit.Critical ? "!" : ""), pos, hit.Critical ? 20 : hit.Periodic ? 11 : age < .1f ? 17 : 14,
                Fade(hit.Critical ? Gold : hit.Periodic ? hit.Color : Colors.White, alpha));
        }
        GrindMeter.Draw(this,_camera,_player,_player.RiderCenter,_settings);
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
            case "prism_beam": case "velocity_cannon": case "ice_lance":
                var tip = b + dir * 14;
                Beam(a, tip, Fade(color, .27f * alpha), 15 * size);
                Beam(a, tip, color, 6 * size * (1 - .5f * t));
                Beam(a, tip, core, 2 * size);
                if (cue.Id == "ice_lance")
                {
                    Spike(tip - dir * 32, tip + dir * 12, 9 * size, color);
                    Spike(tip - dir * 32, tip + dir * 12, 3 * size, core);
                }
                else if (cue.Id == "prism_beam")
                    Beam(a + side * 5, tip + side * 5, Fade(Colors.Cyan, alpha), 1.5f);
                else
                    for (int i = -1; i <= 1; i += 2)
                        Spike(a + side * i * 7, tip + side * i * 13, 2 * size, color);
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
                for (int i = -4; i <= 4; i++)
                {
                    var drop = b + new Vector2(i * radius * .23f, 3 * Mathf.Sin(i * 5 + _time * 7));
                    Mote(drop, size * (8 - Mathf.Abs(i)), Fade(color, .62f * alpha));
                    Mote(drop + Vector2.Up * (4 + 15 * Mathf.PosMod(i * .37f + _time * 2, 1)), 2, core);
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
                        var p = b + Vector2.FromAngle(arm * 2.094f + f * 4 + _time * 8) * (radius * f);
                        Beam(last, p, color, (5 - f * 4) * size);
                        last = p;
                    }
                }
                break;
            case "halo_blades":
                for (int i = -1; i <= 1; i++)
                {
                    float angle = _time * 7 + i * Mathf.Tau / 3;
                    var blade = cue.Follow ? a + Vector2.FromAngle(angle) * radius : a.Lerp(b, .83f) + side * i * 24;
                    var axis = cue.Follow ? Vector2.FromAngle(angle).Orthogonal() : dir;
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
                ArcSegments(a, radius * Mathf.Sqrt(t), 8, .92f, color, 3);
                Erupt(a, radius, t, color, false);
                break;
            default:
                ArcSegments(b, radius * Mathf.Sqrt(t), 8, .86f, color, 2);
                Erupt(b, radius, t, color, cue.Id is "frost_nova" or "shatter");
                break;
        }
    }

    private void Flame(Vector2 start, Vector2 end, Vector2 dir, float size, float alpha)
    {
        Vector2 side = dir.Orthogonal();
        float range = Mathf.Max(25, start.DistanceTo(end) - 9);
        var mouth = start + dir * 10;
        float width = Mathf.Min(34, range * .19f) * size;
        for (int i = -5; i <= 5; i++)
        {
            float wave = Mathf.Sin(_time * 37 + i * 4.8f);
            float spread = i / 5f;
            float reach = range * (1.04f - .26f * Mathf.Abs(spread) + .13f * wave);
            var root = mouth + side * spread * 6;
            var tip = start + dir * reach + side * (spread * width + 3 * wave);
            var mid = root.Lerp(tip, .62f) + side * 4 * Mathf.Cos(i + _time * 24);
            float r = (6 + width * .21f) * (1 - .45f * Mathf.Abs(spread));
            var fire = Fade(i % 2 == 0 ? new Color("ff4918") : new Color("ff8921"), alpha * .9f);
            Spike(mid, root, r, fire);
            Spike(mid, tip, r, fire);
            float phase = Mathf.PosMod(_time * 3.8f + i * .43f, 1);
            var tuft = root.Lerp(tip, .22f + phase * .69f) + side * wave * 3;
            Mote(tuft, r * (.72f + phase * .42f), fire);
            Spike(tuft, tuft + dir * (10 + 16 * phase) + Vector2.Up * (10 + 6 * wave), r * .83f, fire);
            if (i % 2 == 0) Spike(tuft, tuft + dir * (16 + 8 * phase), r * .62f, Fade(new Color("ffcf39"), alpha));
            var ember = tip + dir * (4 + 11 * Mathf.PosMod(_time * 5 + i * .43f, 1)) + Vector2.Up * (6 + wave * 6);
            Mote(ember,1+size,Fade(Hot, alpha));
        }
        Spike(mouth, mouth.Lerp(end, .74f), 7 * size, Fade(Hot, alpha));
    }

    private void Lightning(Vector2 a, Vector2 b, float size, Color color, Color core)
    {
        var normal = a.DirectionTo(b).Orthogonal();
        int steps = Mathf.Clamp((int)(a.DistanceTo(b) / 11), 3, 22);
        Vector2 last = a;
        for (int i = 1; i <= steps; i++)
        {
            var p = a.Lerp(b, (float)i / steps);
            if (i < steps) p += normal * (9 * Mathf.Sin(i * 22.8f + Mathf.Floor(_time * 22)));
            Beam(last, p, color, 5 * size);
            Beam(last, p, core, 2 * size);
            last = p;
        }
    }

    private void Erupt(Vector2 center, float radius, float t, Color color, bool ice)
    {
        int count = radius > 115 ? 21 : 13;
        for (int i = 0; i < count; i++)
        {
            Vector2 d = Vector2.FromAngle(i * Mathf.Tau / count + .11f);
            float length = radius * (.86f + .14f * Mathf.Sin(i * 4)) * Mathf.Min(1, .4f + 2.8f * t);
            Vector2 root = center + d * length * (.18f + .7f * t);
            Vector2 tip = center + d * length;
            float width = Mathf.Min(10, radius * .1f) * (1 - t);
            Spike(root, tip, width, color);
            Spike(root + d.Orthogonal() * width * .25f, tip, width * .37f, Fade(ice ? Colors.White : Hot, color.A));
            if (!ice) Mote(tip + d * t * 13, width * .36f, color);
        }
    }
}
