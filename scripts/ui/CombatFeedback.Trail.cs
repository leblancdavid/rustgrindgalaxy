using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private Marker2D _contact;
    private readonly RandomNumberGenerator _trailRandom = new();
    internal WeatherState RideWeather { get; set; }
    internal Transform3D BoardPose { get; set; }
    private readonly List<(Vector2 Start, Vector2 Velocity, float Born, float Life, bool Spark, Color Tint, float Rain)> _trail = new();
    private readonly List<(Vector3 Near, Vector3 Far, float Born, float Strength)> _wake = new();
    private Vector2 _lastContact;
    private float _spacingLeft;
    private bool _wasGrinding;
    private float _descent;
    private static readonly Color Ion = new("47eaff");
    private static readonly Color Ember = new("ff681d"), Gold = new("ffcd42"), Dust = new("d5c6b2");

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
        for (int i=1;i<_wake.Count;i++)
        {
            var a = _wake[i-1];
            var b = _wake[i];
            float strength = (1-(_time-a.Born)/life)*a.Strength;
            if (strength < .04f) continue;
            Ribbon(a.Near,b.Near,strength);
            Ribbon(a.Far,b.Far,strength*.7f);
        }
    }

    private void Ribbon(Vector3 a, Vector3 b, float strength)
    {
        var side = (b-a).Cross(_camera.GlobalBasis.Z).Normalized()*strength;
        for (int i=0;i<2;i++)
        {
            var width = side*(i==0 ? 2.1f : .65f);
            var tint = i==0 ? Fade(Ion,.26f*strength) : Fade(new Color("a2fbff"),.82f*strength);
            Face(a-width,a+width,b+width,tint);
            Face(a-width,b+width,b-width,tint);
        }
    }

    private void KickUp(Vector2 origin, Vector2 velocity, float life)
    {
        var tint = Dust.Lerp(new Color("f9bb73"),RideWeather.Sand)
            .Lerp(new Color("e0f5ff"),RideWeather.Snow).Lerp(new Color("96d7ed"),RideWeather.Rain);
        velocity.X += RideWeather.Wind*.18f;
        _trail.Add((origin,velocity,_time,life,false,tint,RideWeather.Rain));
    }

    private void DrawBoardTrail()
    {
        bool grind = _player.IsGrinding;
        Vector2 contact = grind ? _contact.GlobalPosition : _player.GlobalPosition;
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
                    KickUp(contact+outward*12,kick*force,.24f+i*.018f);
                }
            }
            _descent = 0;
        }
        if (moving)
        {
            var direction = _player.Velocity.Normalized();
            var up = direction.Orthogonal() * Mathf.Sign(direction.X);
            var cooling = _player.GrindFinish switch
            {
                GrindRail.Surface.IceShelf => new Color("89bcfc"),
                GrindRail.Surface.Neon => Ion,
                GrindRail.Surface.Vine or GrindRail.Surface.Rope => new Color("cdae67"),
                GrindRail.Surface.Stone or GrindRail.Surface.Wall => new Color("dcac91"),
                _ => Ember
            };
            if (grind)
            {
                float pulse = reduced || _settings.ReducedFlash ? 0 : Mathf.Sin(_time*37);
                Mote(contact, 2.6f + pulse*.6f, cooling.Lerp(Hot,.48f));
                Spike(contact, contact - direction * 19, 1.6f, _settings.ReducedFlash ? cooling : Hot);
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
                        var velocity = -direction * _trailRandom.RandfRange(35, 145)
                            + up * _trailRandom.RandfRange(15, 140);
                        _trail.Add((origin, velocity, _time, _trailRandom.RandfRange(.09f, .2f), true,cooling,0));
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
                var tail = (p.Velocity + Vector2.Down * (640 * age)) * .08f;
                var tint = Hot.Lerp(p.Tint,t);
                if (_settings.ReducedFlash) tint = Fade(tint,.52f);
                Spike(center, center - tail, 1.4f - t, tint);
                Mote(center, 1.3f - t, tint);
            }
            else
            {
                float radius = (2 + 6*t)*(1-.75f*p.Rain);
                center.Y += p.Rain*120*age*age;
                Mote(center, radius, Fade(p.Tint, .36f * (1 - t)));
                if (p.Rain > .05f)
                    Spike(center,center-(p.Velocity+Vector2.Down*240*age)*.12f,.8f,Fade(Colors.White,p.Rain*(1-t)));
                else
                    Mote(center + p.Velocity * .09f, radius * .53f, Fade(p.Tint, .25f * (1 - t)));
            }
        }
    }
}
