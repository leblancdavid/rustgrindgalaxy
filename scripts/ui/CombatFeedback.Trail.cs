using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private Marker2D _contact;
    private readonly RandomNumberGenerator _trailRandom = new();
    private readonly List<(Vector2 Start, Vector2 Velocity, float Born, float Life, bool Spark)> _trail = new();
    private Vector2 _lastContact;
    private float _spacingLeft;
    private bool _wasGrinding;
    private float _descent;
    private static readonly Color Ion = new("47eaff");
    private static readonly Color Ember = new("ff681d"), Gold = new("ffcd42"), Dust = new("d5c6b2");

    private void DrawBoardTrail()
    {
        bool grind = _player.IsGrinding;
        Vector2 contact = grind ? _contact.GlobalPosition : _player.GlobalPosition;
        Vector2 step = contact - _lastContact;
        _lastContact = contact;
        float distance = step.Length();
        if (distance > 220 || _player.IsDead)
        {
            _trail.Clear();
            _spacingLeft = 0;
            distance = 0;
        }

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
            float speed = Mathf.Clamp((_player.Velocity.Length()-130)/320,0,1);
            var back = -_player.Velocity.Normalized();
            for (int i=-1; i<=1 && speed>0 && _player.UseWispFx; i+=2)
            {
                float wave = Mathf.Sin(_time*18+i*2);
                var start = contact + Vector2.Up*15 + back.Orthogonal()*(i*17+wave);
                Spike(start,start+back*(14+speed*26+6*wave),1.4f*speed,Fade(Ion,.56f*speed));
                Spike(start,start+back*(12+speed*10),.65f*speed,Fade(Colors.White,.8f*speed));
            }
        }
        else
        {
            if (_descent > 170 && !_player.IsDead && !grind && _player.UseDustFx && step.LengthSquared()<10000)
            {
                for (int i=0; i<8; i++)
                {
                    var kick = new Vector2((i%2 == 0 ? -1 : 1)*(34+i*9),-18-i*3);
                    _trail.Add((contact,kick,_time,.24f+i*.018f,false));
                }
            }
            _descent = 0;
        }
        if (moving)
        {
            var direction = _player.Velocity.Normalized();
            var up = direction.Orthogonal() * Mathf.Sign(direction.X);
            if (grind)
            {
                Mote(contact, 4 + Mathf.Sin(_time * 70), Gold);
                Spike(contact, contact - direction * 19, 2, Hot);
            }
            // Space bursts along the path so fast rides leave a continuous trail.
            _spacingLeft -= distance;
            while (_spacingLeft <= 0)
            {
                var origin = contact + step.Normalized() * _spacingLeft;
                if (grind)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var velocity = -direction * _trailRandom.RandfRange(35, 145)
                            + up * _trailRandom.RandfRange(15, 140);
                        _trail.Add((origin, velocity, _time, _trailRandom.RandfRange(.09f, .2f), true));
                    }
                    _spacingLeft += 6;
                }
                else
                {
                    var velocity = -direction * _trailRandom.RandfRange(16, 42)
                        + Vector2.Up * _trailRandom.RandfRange(20, 42);
                    _trail.Add((origin - direction * 12, velocity, _time, _trailRandom.RandfRange(.26f, .42f), false));
                    _spacingLeft += _trailRandom.RandfRange(7, 12);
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
                Spike(center, center - tail, 1.6f - t, Hot.Lerp(Ember, t));
                Mote(center, 1.5f - t, Gold.Lerp(Ember, t));
            }
            else
            {
                float radius = 3 + 7 * t;
                Mote(center, radius, Fade(Dust, .55f * (1 - t)));
                Mote(center + p.Velocity * .14f, radius * .56f, Fade(Dust, .38f * (1 - t)));
            }
        }
    }
}
