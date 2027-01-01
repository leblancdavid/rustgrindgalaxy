using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private readonly RandomNumberGenerator _trailRandom = new();
    internal WeatherState RideWeather { get; set; }
    internal Transform3D BoardPose { get; set; }
    private enum Chip { Dust, Filing, Ice, Wood, Leaf, Rock, Shard, Arc }
    private readonly List<(Vector2 Start, Vector2 Velocity, float Born, float Life, Chip Kind, Color Tint, float Rain)> _trail = new();
    private readonly List<(Vector3 Near, Vector3 Far, float Born, float Strength)> _wake = new();
    private Vector2 _lastContact;
    private float _spacingLeft, _nextDust;
    private bool _wasGrinding;
    private float _descent;
    private Vector2 _skyStart, _skyEnd;
    private float _skyOpened = -1;

    internal void RevealSkyRail(GrindRail rail)
    {
        _skyOpened = _time;
        _skyStart = rail.StartPoint;
        _skyEnd = rail.EndPoint;
    }

    private void DrawSkyRail()
    {
        float age = (_time-_skyOpened)/.65f;
        if (age>=1) return;
        var tint = Fade(new("c49aff"),(_settings.ReducedFlash ? .42f : .9f)*(1-Mathf.SmoothStep(.66f,1,age)));
        var start = RailPoint(_skyStart);
        var end = RailPoint(_skyEnd);
        for (int i=0;i<9;i++)
        {
            float t = (i+.5f)/9;
            if (!_settings.ReducedMotion && age<t*.44f) continue;
            var point = start.Lerp(end,t)+Vector2.Up*6;
            for (int side=-1;side<=1;side+=2) Beam(point+new Vector2(side*7,-7),point,tint,2.5f);
        }
        if (_settings.ReducedMotion || age>.5f) return;
        var head = start.Lerp(end,age*2);
        Filament(start.Lerp(end,Mathf.Max(0,age*2-.2f)),head,3,tint);
        Glint(head,15,tint);
    }
    private static readonly Color Ion = new("47eaff");
    private static readonly Color Ember = new("ff681d"), Gold = new("ffcd42"), Dust = new("d5c6b2");

    private (Chip Kind,Color Tint) Friction => _player.ActiveRail?.Mineral is { } mineral ?
        (mineral switch {
            MineralType.Umbra => Chip.Arc, MineralType.Azure => Chip.Ice,
            MineralType.Verdant => Chip.Leaf, MineralType.Lumen => Chip.Shard, _ => Chip.Filing
        },GrindRail.Inlay(mineral)) : _player.GrindFinish switch
    {
        GrindRail.Surface.IceShelf => (Chip.Ice,new("a1e6ff")),
        GrindRail.Surface.Neon or GrindRail.Surface.Induction => (Chip.Arc,Ion),
        GrindRail.Surface.Vine => (Chip.Leaf,new("a6eb5a")),
        GrindRail.Surface.Rope or GrindRail.Surface.Timber => (Chip.Wood,new("f1b566")),
        GrindRail.Surface.Stone or GrindRail.Surface.Wall or GrindRail.Surface.Ledge or GrindRail.Surface.Spine => (Chip.Rock,new("c4ac9b")),
        GrindRail.Surface.Geode => (Chip.Shard,new("db9aff")),
        GrindRail.Surface.Chain or GrindRail.Surface.Truss => (Chip.Filing,new("8ec9ff")),
        _ => (Chip.Filing,Ember)
    };

    private void LightBoard(CombatLighting lights)
    {
        if (_player.IsDead || _player.IsRecovering || !_rider.Frame.Visible) return;
        if (_player.IsGrinding && _player.UseSparkFx)
        {
            var patch = _rider.GrindContact;
            float speed = Mathf.Clamp(_player.Velocity.Length()/280,0,1);
            float pulse = _settings.ReducedMotion ? 0 : .48f*Mathf.Sin(23*_time)+.26f*Mathf.Sin(39*_time);
            var (kind,tint) = Friction;
            float heat = kind switch
            {
                Chip.Ice => .12f,
                Chip.Shard => .26f,
                Chip.Leaf or Chip.Wood or Chip.Rock => .29f,
                _ => .82f
            };
            lights.Offer(patch,tint,51+11*speed,heat*(5.5f+speed*1.9f+pulse));
        }
        else if (!_settings.ReducedMotion && _rider.JetPower>.04f)
        {
            var (start,control,_) = _rider.SteeringJet(0);
            lights.Offer(start.Lerp(control,.55f),_rider.BoardTint,28,2.2f*_rider.JetPower);
        }
    }

    private void DrawWake()
    {
        float speed = Mathf.Clamp((_player.Velocity.Length()-105)/260,0,1);
        if (_settings.ReducedMotion || !_player.UseWispFx || _player.BoardCharge <= 0 || _player.IsDead)
        {
            _wake.Clear();
            return;
        }
        float heat = _player.DriveHeat;
        // Tuck the wake in as the pack takes over. A long history here would
        // draw loops across the rider at each turn, especially at full heat.
        float spin = Mathf.SmoothStep(0,.5f,_rider.JetPower);
        float life = Mathf.Lerp(.15f+.08f*heat,.055f,spin);
        float intensity = heat*(_settings.ReducedFlash ? .35f : 1);
        speed = Mathf.Min(1,speed*(1+intensity))*(1-.65f*spin);
        while (_wake.Count > 0 && _time-_wake[0].Born >= life) _wake.RemoveAt(0);
        // Sample both edges in world space so board rolls twist the trailing pair.
        if ((speed > 0 || _wake.Count > 0 && _wake[^1].Strength > 0) &&
            (_wake.Count == 0 || _time-_wake[^1].Born >= .006f))
        {
            float tail = -7*_rider.FacingSide;
            _wake.Add((BoardPose * new Vector3(tail,0,7),BoardPose * new Vector3(tail,0,-7),_time,speed*_player.BoardCharge));
        }
        if (_wake.Count < 2) return;
        var view = _camera.GlobalBasis.Z;
        Ribbon(true,view,life,intensity);
        Ribbon(false,view,life,intensity);
    }

    // Both edges follow the actual 3D board through a roll. Carry each cross
    // section into the next segment, including when a deck tip reverses.
    private void Ribbon(bool near, Vector3 view, float life, float intensity)
    {
        var side = Vector3.Zero;
        var data = new Vector2((float)Brush.Ribbon,near ? .1f : .65f);
        var tint = _rider.TrailTint.Lightened(.24f*intensity);
        float opacity = (.67f+.26f*intensity)*(_settings.ReducedFlash ? .55f : 1);
        var ice = tint.Lightened(.58f);
        for (int i=_wake.Count-1;i>0;i--)
        {
            var a = near ? _wake[i].Near : _wake[i].Far;
            var b = near ? _wake[i-1].Near : _wake[i-1].Far;
            var next = (b-a).Cross(view).Normalized();
            if (next==Vector3.Zero) continue;
            if (side==Vector3.Zero) side = next;
            else if (next.Dot(side)<0) next = -next;
            float u = (_time-_wake[i].Born)/life;
            float v = (_time-_wake[i-1].Born)/life;
            float start = (1-u)*_wake[i].Strength*(near ? 1 : .7f);
            float end = (1-v)*_wake[i-1].Strength*(near ? 1 : .7f);
            var left = side*(4.2f*start);
            var right = next*(4.2f*end);
            Quad(a-left,a+left,b+right,b-right,Fade(tint,opacity*start),Fade(tint,opacity*end),u,v,data);
            Quad(a-left*.14f,a+left*.14f,b+right*.14f,b-right*.14f,
                Fade(ice,opacity*start),Fade(ice,opacity*end),u,v,default);
            side = next;
        }
    }

    private void KickUp(Vector2 origin,Vector2 outward,Vector2 up,float force = 0,int index = 0)
    {
        var zone = SampleBiome();
        if (zone == Biome.Underwater)
        {
            if (force>0 && !_settings.ReducedMotion && !_player.IsRecovering)
                ReleaseBubble(Plane(MissionView3D.Point(origin)),outward*force*_trailRandom.RandfRange(22,73));
            return;
        }
        if (zone is { } biome && !_settings.ReducedMotion && !_player.IsRecovering &&
            ScatterGround(biome,origin,outward,up,force)) return;

        var at = Plane(MissionView3D.Point(origin));
        var velocity = force>0
            ? (outward*(66+index*15)+up*_trailRandom.RandfRange(11,48))*force
            : outward*_trailRandom.RandfRange(16,42)+up*_trailRandom.RandfRange(20,42);
        float life = force>0 ? .24f+index*.018f : _trailRandom.RandfRange(.26f,.42f);
        var tint = Dust.Lerp(new Color("f9bb73"),RideWeather.Sand)
            .Lerp(new Color("e0f5ff"),RideWeather.Snow).Lerp(new Color("96d7ed"),RideWeather.Rain);
        // Rolling dust is sampled by the distance loop below. Rate-limit
        // those samples without requiring an exact frame boundary.
        if (force>0 || _time>=_nextDust)
        {
            // Overlapping dust catches the track lamps. Leave the bright accents
            // to the fragments, especially on a landing under a light.
            var soil = zone is { } region ? tint.Lerp(Accents[(int)region],.22f).Darkened(.24f) : tint;
            Smoke(at+up*2,velocity,Fade(soil,(force>0 ? .69f : .37f)*(1-.73f*RideWeather.Rain)),
                8+force*7,life+.12f,force>0 ? 15 : 7,surfaceNormal:up);
            _nextDust = _time+1f/12;
        }
        velocity.X += RideWeather.Wind*.18f;
        _trail.Add((at,velocity,_time,life,Chip.Dust,tint,RideWeather.Rain));
    }

    private float _touchTime = -1;
    private Vector2 _touch, _normal;
    private int _landedCount;

    private void Touchdown(int count)
    {
        if (!_player.LastLandingPerfect || !_player.IsOnFloor()) return;
        _touchTime = _time;
        _landedCount = count;
        _touch = _player.GlobalPosition;
        _normal = _player.GetFloorNormal();
    }

    private void LandingSweep()
    {
        float t = (_time-_touchTime)/.42f;
        if (t>=1 || _player.IsDead) return;
        float spread = _settings.ReducedMotion ? .26f : t*(2-t);
        float opacity = (1-t*t)*(_settings.ReducedFlash ? .45f : 1);
        var center = _touch+_normal*3;
        for (int s=-1;s<=1;s+=2)
        {
            var axis = s*_normal.Orthogonal();
            var tip = center+axis*(19+spread*65);
            var tail = center+axis*(12+spread*25);
            Sweep(tail,tip+_normal*4,tip+_normal*10,3.4f,Fade(Gold,opacity));
            Filament(tail,tip,1.6f,Fade(Hot,opacity));
            Stamp(Brush.Optical,tip,new Vector2(12,5)*(1-t),Fade(Gold,opacity),axis.Angle());
            if (_landedCount<2 || _settings.ReducedMotion) continue;
            for (int i=0;i<Mathf.Min(_landedCount+1,6);i++)
            {
                var star = center+axis*(21+spread*(18+13*i))+_normal*(10+(i%3+1)*14*4*t*(1-t));
                Stamp(Brush.Optical,star,new Vector2(8,5)*(1-t),Fade(i%2==0 ? Gold : _rider.TrailTint,opacity),s*t*3);
            }
        }
    }

    private void PackExhaust(int side)
    {
        // Keep the plumes at the ports' actual depth so the suit hides them
        // naturally as Ren turns toward the camera.
        var (a,bend,b) = _rider.SteeringJet(side);
        var edge = (b-a).Cross(_camera.GlobalBasis.Z).Normalized();
        float power = Mathf.Sqrt(_rider.JetPower);
        float opacity = (_settings.ReducedFlash ? .44f : .88f)*power;
        var brush = _rider.DriveMineral switch
        {
            MineralType.Cinder => Brush.Fire, MineralType.Azure => Brush.Crystal, _ => Brush.Ribbon
        };
        var data = new Vector2((float)brush,side*.3f);
        var shoulder = a.Lerp(bend,.5f).Lerp(bend.Lerp(b,.5f),.5f);
        var lip = edge*(1.35f*power);
        var flare = edge*(brush == Brush.Fire ? 2.1f : 1.65f)*power;
        var color = Fade(_rider.TrailTint,opacity);
        Quad(a-lip,a+lip,shoulder+flare,shoulder-flare,color,color,0,.5f,data);
        Quad(shoulder-flare,shoulder+flare,b,b,color,Fade(color,0),.5f,1,data);
        var core = lip*.57f;
        Quad(a-core,a+core,shoulder,shoulder,Fade(Hot,opacity),Fade(Hot,opacity*.3f),0,1,default);
    }

    private void Exhaust(Vector2 a,Vector2 bend,Vector2 b,float opacity)
    {
        var tint = _rider.TrailTint;
        var jet = _rider.DriveMineral;
        var axis = a.DirectionTo(b);
        var edge = axis.Orthogonal();
        var offset = (bend-a.Lerp(b,.5f))*.5f;
        float phase = _time*19+2*axis.Angle();
        float roll = Mathf.Sin(phase);
        float scale = Mathf.Clamp(a.DistanceTo(b)/31,.3f,1);
        float width = scale*(jet switch { MineralType.Cinder => 4.4f, MineralType.Lumen => 1.7f, _ => 3.3f });
        var brush = jet switch { MineralType.Cinder => Brush.Fire, MineralType.Azure => Brush.Crystal, _ => Brush.Ribbon };
        Sweep(a,bend,b,width,Fade(tint.Darkened(.32f),opacity),.5f,brush:brush);
        if (jet is MineralType.Verdant or MineralType.Umbra)
        {
            float split = scale*(jet == MineralType.Verdant ? 5+roll : 7*roll);
            for (int s=-1;s<=1;s+=2)
                Sweep(a,bend+s*edge*split,b-s*edge*(split*.42f),1.7f*scale,Fade(tint,opacity),.4f);
        }
        else if (jet == MineralType.Solar)
        {
            for (int i=0;i<3;i++)
                Crescent(Bow(a,b,offset,.26f+i*.29f+.04f*roll),axis,1,(4-i)*scale,1.2f*scale,Fade(tint,opacity));
        }
        else Sweep(a,a.Lerp(bend,.87f),Bow(a,b,offset,.87f),width*.72f,Fade(tint,opacity),.62f,brush:brush);
        float core = .61f+.07f*roll;
        Sweep(a,a.Lerp(bend,core),Bow(a,b,offset,core),1.25f*scale,Fade(Hot,opacity),.78f);
        // Two wisps wind around the core. Fade the far half of each turn
        // and carry the tips along the same curve as the nozzle and flame.
        for (int i=0;i<2;i++)
        {
            float u = Mathf.PosMod(_time*4+i*.5f,1);
            float angle = phase-u*Mathf.Tau;
            var tip = Bow(a,b,offset,.28f+.84f*u)+edge*(scale*(2+2*u)*Mathf.Sin(angle));
            var tail = Bow(a,b,offset,.08f+.78f*u);
            var turn = tail.Lerp(tip,.5f)+edge*(scale*3*Mathf.Cos(angle));
            float alpha = Mathf.Sin(u*Mathf.Pi)*(.71f+.27f*Mathf.Cos(angle));
            Sweep(tail,turn,tip,scale,Fade(tint.Lightened(.47f),opacity*alpha),0,0,5);
        }
    }

    private void DrawBoardTrail(PassageTile passage)
    {
        DrawSkyRail();
        bool wall = _player.IsWallRiding;
        bool grind = _player.IsGrinding || wall;
        Vector2 contact = wall ? Plane(BoardPose.Origin-BoardPose.Basis.Y*3) :
            grind ? Plane(_rider.GrindContact) : _player.GlobalPosition;
        bool channel = !grind && passage != null && passage.OnSurface(contact);
        Vector2 step = contact - _lastContact;
        _lastContact = contact;
        float distance = step.Length();
        bool reset = distance > 90 || _player.IsDead || !_rider.Frame.Visible;
        if (reset)
        {
            _trail.Clear();
            _biomeTrail.Clear();
            _wake.Clear();
            _descent = 0;
            _touchTime = -1;
            _spacingLeft = 0;
            distance = 0;
            if (!_rider.Frame.Visible)
            {
                DrawSpray(null,false,true);
                return;
            }
        }

        DrawWake();
        LandingSweep();
        if (!_settings.ReducedMotion && !_player.IsDead && !_player.IsRecovering)
        {
            if (_rider.JetPower>.04f)
            {
                PackExhaust(-1);
                PackExhaust(1);
            }
            else if ((grind || _player.IsOnFloor()) && _player.DriveHeat>0 && _player.Velocity.LengthSquared()>60*60)
            {
                // Anchor to the board's trailing end even on a reversed grind.
                var travel = _player.Velocity.Normalized();
                var edge = Plane(BoardPose * new Vector3(17,0,0)) - Plane(BoardPose.Origin);
                var tail = Plane(BoardPose.Origin) - edge*Mathf.Sign(edge.Dot(travel));
                var jet = -travel*(9+13*_player.DriveHeat);
                Exhaust(tail,tail+jet*.43f+Vector2.Up*4,tail+jet,(_settings.ReducedFlash ? .4f : .85f)*_player.DriveHeat);
            }
        }
        bool reduced = _settings.ReducedMotion;
        bool moving = !_player.IsDead && (grind ? _player.UseSparkFx :
            _player.UseDustFx && _player.IsOnFloor() && Mathf.Abs(_player.Velocity.X) > _player.MoveSpeedThreshold);
        DrawSpray(channel ? passage : null,moving,reset);
        if (channel) moving = false;
        if (!moving || _spacingLeft == 0 || grind != _wasGrinding)
        {
            _spacingLeft = 0;
            distance = 0;
        }
        _wasGrinding = grind;
        if (!grind && !_player.IsOnFloor() && !_player.IsDead)
        {
            _descent = _player.Velocity.Y;
        }
        else
        {
            if (_descent > 170 && !_player.IsDead && !grind && !channel && _player.UseDustFx)
            {
                var normal = _player.GetFloorNormal();
                float force = Mathf.Clamp(_descent/320,.6f,1.5f);
                for (int i=0; i<(reduced ? 4 : 10); i++)
                {
                    var outward = normal.Orthogonal()*(i%2 == 0 ? -1 : 1);
                    KickUp(contact+outward*12,outward,normal,force,i);
                }
            }
            _descent = 0;
        }
        if (moving)
        {
            var direction = _player.Velocity.Normalized();
            var up = grind ? direction.Orthogonal() * Mathf.Sign(direction.X) : _player.GetFloorNormal();
            var (kind,cooling) = wall ? (Chip.Arc,new Color("b29bff")) : Friction;
            bool hot = kind is Chip.Arc or Chip.Filing;
            if (grind)
            {
                float pulse = reduced || _settings.ReducedFlash ? 0 : Mathf.Sin(_time*37);
                var flare = Fade(cooling,(_settings.ReducedFlash ? .46f : 1)*(hot ? .91f : .37f));
                Stamp(Brush.Flash,contact,new(13+pulse*1.2f,4),flare,direction.Angle());
                if (hot)
                {
                    float speed = Mathf.Clamp(_player.Velocity.Length()/280,0,1);
                    Filament(contact-direction*(8+speed*15+2*pulse),contact,1.3f,flare);
                    Stamp(Brush.Halo,contact-direction*4,new(15,3+3*speed),Fade(cooling,flare.A*.57f),direction.Angle());
                }
                if (kind is not (Chip.Leaf or Chip.Arc) && EmitAt(kind==Chip.Rock ? 15 : 7))
                    Smoke(contact,-direction*53+up*21,Fade(Ash.Lerp(cooling,hot ? .2f : .74f),.52f),7,.31f,17);
            }
            // Space bursts along the path so fast rides leave a continuous trail.
            _spacingLeft -= distance;
            while (_spacingLeft <= 0)
            {
                var origin = contact + step.Normalized() * _spacingLeft;
                if (grind)
                {
                    for (int i = 0; i < (reduced || kind is Chip.Leaf or Chip.Arc ? 1 : hot ? 3 : 2); i++)
                    {
                        var velocity = -direction * _trailRandom.RandfRange(65, 201)
                            + up * _trailRandom.RandfRange(17, i==1 ? 165 : 94);
                        if (kind==Chip.Filing)
                            velocity += -direction*Mathf.Min(121,_player.Velocity.Length()*.39f)+up*(i==1 ? 43 : 9);
                        float life = _trailRandom.RandfRange(.16f,.28f);
                        if (kind==Chip.Leaf) { velocity *= .46f; life *= 1.7f; }
                        if (kind==Chip.Arc) life *= .57f;
                        if (kind==Chip.Rock) velocity *= .64f;
                        _trail.Add((origin,velocity,_time,life,kind,cooling,0));
                    }
                    _spacingLeft += reduced ? 10 : 6;
                }
                else
                {
                    var back = up.Orthogonal()*Mathf.Sign(direction.X);
                    KickUp(origin+back*12,back,up);
                    _spacingLeft += reduced ? 20 : _trailRandom.RandfRange(7, 12);
                }
            }
        }

        DrawBiomeTrail(passage);
        for (int i = _trail.Count - 1; i >= 0; i--)
        {
            var p = _trail[i];
            float age = _time - p.Born;
            float t = age / p.Life;
            if (t >= 1)
            {
                _trail.RemoveAt(i);
                continue;
            }
            var center = p.Start + p.Velocity * age;
            if (p.Kind == Chip.Arc)
            {
                var foot = p.Start+p.Velocity*age*.4f;
                float alpha = (1-t)*(_settings.ReducedFlash ? .45f : 1);
                Lightning(foot,center+Vector2.Up*5,.62f,Fade(p.Tint,alpha),Fade(Hot,alpha));
            }
            else if (p.Kind == Chip.Filing)
            {
                center.Y += 320 * age * age;
                float span = Mathf.Min(age,.092f-.056f*t);
                var tail = center-(p.Velocity+Vector2.Down*(640*age-320*span))*span;
                var tint = p.Tint.Lerp(Hot,.42f*(1-t)*(1-t)).Darkened(.23f*t);
                float alpha = (1-Mathf.SmoothStep(.42f,1,t))*(_settings.ReducedFlash ? .48f : 1);
                Filament(tail,center,(.66f+(p.Life-.16f)*3.5f)*(1-.48f*t),Fade(tint,alpha));
            }
            else if (p.Kind != Chip.Dust)
            {
                float angle = p.Velocity.Angle()+(reduced ? 0 : t*(3+17*p.Life));
                center.Y += (p.Kind switch { Chip.Leaf => 109, Chip.Rock => 495, _ => 316 })*age*age;
                if (p.Kind == Chip.Leaf && !reduced) center.X += 6*Mathf.Sin(t*7);
                float size = (.67f+1.9f*p.Life)*(1-.45f*t);
                float alpha = (1-t*t)*(_settings.ReducedFlash ? .65f : 1);
                var axis = Vector2.FromAngle(angle)*size;
                var side = axis.Orthogonal();
                if (p.Kind==Chip.Leaf)
                {
                    Sweep(center-axis*4,center+side*2,center+axis*4,2.6f,Fade(p.Tint,alpha),0,0,4,Brush.Plain);
                    Beam(center-axis*4,center+axis*2,Fade(new Color("337840"),alpha),.8f);
                }
                else if (p.Kind==Chip.Wood)
                {
                    Spike(center-axis*3,center+axis*5,size,Fade(p.Tint,alpha));
                    Beam(center-axis*3,center+axis*2,Fade(new Color("8c472a"),alpha),.63f);
                }
                else
                {
                    var tip = center+axis*(p.Kind==Chip.Shard ? 5 : 2.35f);
                    var basePoint = center-axis*2;
                    var light = p.Kind==Chip.Rock ? p.Tint : p.Tint.Lightened(.65f);
                    Face(Point(basePoint),Point(center+side*1.8f),Point(tip),Fade(light,alpha));
                    Face(Point(basePoint),Point(tip),Point(center-side*1.4f),Fade(p.Tint.Darkened(.32f),alpha));
                }
            }
            else
            {
                float radius = (1.1f + 2.6f*t)*(1-.53f*p.Rain);
                center.Y += p.Rain*120*age*age;
                Mote(center, radius, Fade(p.Tint, .36f * (1 - t)));
                if (p.Rain > .05f)
                    Spike(center,center-(p.Velocity+Vector2.Down*240*age)*.12f,.8f,Fade(Colors.White,p.Rain*(1-t)));
                else if (!reduced)
                    Spike(center,center-p.Velocity*.04f,radius*.56f,Fade(p.Tint,.52f*(1-t)));
            }
        }
    }
}
