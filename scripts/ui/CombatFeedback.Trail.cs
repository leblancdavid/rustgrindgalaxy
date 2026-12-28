using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private readonly RandomNumberGenerator _trailRandom = new();
    internal WeatherState RideWeather { get; set; }
    internal Transform3D BoardPose { get; set; }
    private readonly List<(Vector2 Start, Vector2 Velocity, float Born, float Life, bool Spark, Color Tint, float Rain)> _trail = new();
    private readonly List<(Vector3 Near, Vector3 Far, float Born, float Strength)> _wake = new();
    private Vector2 _lastContact;
    private float _spacingLeft, _nextDust;
    private bool _wasGrinding;
    private float _descent;
    private static readonly Color Ion = new("47eaff");
    private static readonly Color Ember = new("ff681d"), Gold = new("ffcd42"), Dust = new("d5c6b2");

    private Color GrindTint => _player.GrindFinish switch
    {
        GrindRail.Surface.IceShelf => new("89bcfc"),
        GrindRail.Surface.Neon or GrindRail.Surface.Induction => Ion,
        GrindRail.Surface.Vine or GrindRail.Surface.Rope or GrindRail.Surface.Timber => new("ffae47"),
        GrindRail.Surface.Stone or GrindRail.Surface.Wall or GrindRail.Surface.Spine => new("ff9563"),
        GrindRail.Surface.Geode => new("d69aff"),
        GrindRail.Surface.Chain or GrindRail.Surface.Truss => new("8ec9ff"),
        _ => Ember
    };

    private void LightBoard(CombatLighting lights)
    {
        if (_player.IsDead || _player.IsRecovering) return;
        if (_player.IsGrinding && _player.UseSparkFx)
        {
            var patch = _rider.GrindContact;
            float speed = Mathf.Clamp(_player.Velocity.Length()/280,0,1);
            float pulse = _settings.ReducedMotion ? 0 : .48f*Mathf.Sin(23*_time)+.26f*Mathf.Sin(39*_time);
            lights.Offer(patch,GrindTint,51+11*speed,5.5f+speed*1.9f+pulse);
        }
        else if (!_settings.ReducedMotion)
        {
            var (start,control,_,power) = _rider.SteeringJet();
            if (power>0) lights.Offer(start.Lerp(control,.55f),_rider.BoardTint,48,3.9f*power);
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
        const float life = .19f;
        while (_wake.Count > 0 && _time-_wake[0].Born >= life) _wake.RemoveAt(0);
        // Sample both edges in world space so board rolls twist the trailing pair.
        if ((speed > 0 || _wake.Count > 0 && _wake[^1].Strength > 0) &&
            (_wake.Count == 0 || _time-_wake[^1].Born >= .006f))
            _wake.Add((BoardPose * new Vector3(-7,0,7),BoardPose * new Vector3(-7,0,-7),_time,speed*_player.BoardCharge));
        if (_wake.Count < 2) return;
        var view = _camera.GlobalBasis.Z;
        Ribbon(true,view,life);
        Ribbon(false,view,life);
    }

    // Both edges follow the actual 3D board through a roll. Carry each cross
    // section into the next segment, including when a deck tip reverses.
    private void Ribbon(bool near, Vector3 view, float life)
    {
        var side = Vector3.Zero;
        var data = new Vector2((float)Brush.Ribbon,near ? .1f : .65f);
        var tint = _rider.BoardTint;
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
            var left = side*(3.2f*start);
            var right = next*(3.2f*end);
            Quad(a-left,a+left,b+right,b-right,Fade(tint,.58f*start),Fade(tint,.58f*end),u,v,data);
            Quad(a-left*.21f,a+left*.21f,b+right*.21f,b-right*.21f,
                Fade(ice,.77f*start),Fade(ice,.77f*end),u,v,default);
            side = next;
        }
    }

    private void KickUp(Vector2 origin, Vector2 velocity, float life, float force = 0)
    {
        var tint = Dust.Lerp(new Color("f9bb73"),RideWeather.Sand)
            .Lerp(new Color("e0f5ff"),RideWeather.Snow).Lerp(new Color("96d7ed"),RideWeather.Rain);
        // Rolling dust is sampled by the distance loop below. Rate-limit
        // those samples without requiring an exact frame boundary.
        if (force>0 || _time>=_nextDust)
        {
            Smoke(origin+Vector2.Up*2,velocity,Fade(tint,(force>0 ? .63f : .37f)*(1-.73f*RideWeather.Rain)),
                7+force*6,life+.12f,force>0 ? 15 : 7);
            _nextDust = _time+1f/12;
        }
        velocity.X += RideWeather.Wind*.18f;
        _trail.Add((origin,velocity,_time,life,false,tint,RideWeather.Rain));
    }

    private void DrawBoardTrail()
    {
        bool grind = _player.IsGrinding;
        Vector2 contact = grind ? Plane(_rider.GrindContact) : _player.GlobalPosition;
        Vector2 step = contact - _lastContact;
        _lastContact = contact;
        float distance = step.Length();
        if (distance > 90 || _player.IsDead)
        {
            _trail.Clear();
            _wake.Clear();
            _descent = 0;
            _spacingLeft = 0;
            distance = 0;
        }

        DrawWake();
        if (!_settings.ReducedMotion && !_player.IsDead && !_player.IsRecovering)
        {
            var (start,control,end,power) = _rider.SteeringJet();
            if (power>0)
            {
                var a = Plane(start);
                var bend = Plane(control);
                var b = Plane(end);
                var offset = (bend-a.Lerp(b,.5f))*.5f;
                float opacity = (_settings.ReducedFlash ? .46f : .91f)*Mathf.Sqrt(power);
                var tint = _rider.BoardTint;
                Sweep(a,bend,b,4.5f,Fade(tint.Darkened(.32f),opacity),.5f);
                Sweep(a,a.Lerp(bend,.87f),Bow(a,b,offset,.87f),3.2f,Fade(tint,opacity),.62f);
                Sweep(a,a.Lerp(bend,.68f),Bow(a,b,offset,.68f),1.8f,Fade(Hot,opacity),.78f);
                float travel = Mathf.PosMod(_time*5,1);
                var spark = Bow(a,b,offset,.74f+travel*.4f);
                Mote(spark,1.5f-travel,Fade(tint,opacity*(1-travel)));
            }
        }
        bool reduced = _settings.ReducedMotion;
        bool moving = !_player.IsDead && (grind ? _player.UseSparkFx :
            _player.UseDustFx && _player.IsOnFloor() && Mathf.Abs(_player.Velocity.X) > _player.MoveSpeedThreshold);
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
            if (_descent > 170 && !_player.IsDead && !grind && _player.UseDustFx)
            {
                var normal = _player.GetFloorNormal();
                float force = Mathf.Clamp(_descent/320,.6f,1.5f);
                for (int i=0; i<(reduced ? 4 : 10); i++)
                {
                    var outward = normal.Orthogonal()*(i%2 == 0 ? -1 : 1);
                    float lift = _trailRandom.RandfRange(12,52);
                    var kick = outward*(34+i*9)+normal*lift;
                    KickUp(contact+outward*12,kick*force,.24f+i*.018f,force);
                }
            }
            _descent = 0;
        }
        if (moving)
        {
            var direction = _player.Velocity.Normalized();
            var up = direction.Orthogonal() * Mathf.Sign(direction.X);
            var cooling = GrindTint;
            if (grind)
            {
                float pulse = reduced || _settings.ReducedFlash ? 0 : Mathf.Sin(_time*37);
                var flare = Fade(cooling,_settings.ReducedFlash ? .46f : 1);
                Stamp(Brush.Flash,contact,new(12+pulse*1.2f,6),flare,direction.Angle());
                Filament(contact-direction*(18+3*pulse),contact,1.38f,flare);
                if (EmitAt(9)) Smoke(contact,-direction*53+up*21,Fade(Ash.Lerp(cooling,.2f),.58f),7,.31f,17);
            }
            // Space bursts along the path so fast rides leave a continuous trail.
            _spacingLeft -= distance;
            while (_spacingLeft <= 0)
            {
                var origin = contact + step.Normalized() * _spacingLeft;
                if (grind)
                {
                    for (int i = 0; i < (reduced ? 1 : 3); i++)
                    {
                        var velocity = -direction * _trailRandom.RandfRange(65, 201)
                            + up * _trailRandom.RandfRange(17, i==1 ? 165 : 94);
                        _trail.Add((origin, velocity, _time, _trailRandom.RandfRange(.125f,.25f), true,cooling,0));
                    }
                    _spacingLeft += reduced ? 10 : 6;
                }
                else
                {
                    var velocity = -direction * _trailRandom.RandfRange(16, 42)
                        + up * _trailRandom.RandfRange(20, 42);
                    KickUp(origin - direction * 12, velocity, _trailRandom.RandfRange(.26f, .42f));
                    _spacingLeft += reduced ? 20 : _trailRandom.RandfRange(7, 12);
                }
            }
        }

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
            if (p.Spark)
            {
                center.Y += 320 * age * age;
                float span = Mathf.Min(age,.09f-.044f*t);
                var tail = center-(p.Velocity+Vector2.Down*(640*age-320*span))*span;
                var tint = p.Tint.Lerp(Hot,.21f*(1-t));
                float alpha = (1-Mathf.SmoothStep(.42f,1,t))*(_settings.ReducedFlash ? .48f : 1);
                Filament(tail,center,1.12f-.61f*t,Fade(tint,alpha));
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
