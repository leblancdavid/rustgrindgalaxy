using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private readonly record struct Spray(Vector2 Start, Vector2 Velocity, FlowSurface Surface,
        float Born, float Life, float Size);
    private readonly List<Spray> _spray = new();
    private readonly List<(Vector3 A, Vector3 B, FlowSurface Surface, float Born)> _tracks = new();
    private Vector3? _lastSkim;
    private FlowSurface _lastSurface;
    private (Vector2 At, Vector2 Up, FlowSurface Surface, float Force, float Born) _splash;
    private static readonly Color Foam = new("bcfaff"), Glacier = new("56caff"), Powder = new("edf6ff");

    private void DrawSpray(PassageTile tile, bool moving, bool reset)
    {
        if (reset || _settings.ReducedMotion || !_player.UseDustFx)
        {
            _lastSkim = null;
            _spray.Clear();
            _tracks.Clear();
            _splash = default;
            return;
        }
        float alpha = _settings.ReducedFlash ? .48f : 1;
        if (!_player.IsOnFloor() || !moving || _player.IsGrinding) _lastSkim = null;
        else if (tile == null)
        {
            // Snow also collects outside Powder Falls. Reject the underside of
            // bridges, lift platforms and the empty space beyond a ramp lip.
            if (_player.GetParent() is World world)
            {
                var floor = world.ActiveLevel.TileGenerator.ActiveTiles[world.SegmentIndex];
                float x = _player.Position.X;
                float y = floor.GetGroundYAt(x-floor.Position.X);
                if ((MissionRoute.Habitat(floor.Zone)==Biome.Mountain || RideWeather.Snow>.55f)
                    && y!=-1 && Mathf.Abs(floor.Position.Y+y-_player.Position.Y)<10)
                    TrackTo(new(x,1-floor.Position.Y-y,0),FlowSurface.Snow,Vector2.Zero,0);
                else _lastSkim = null;
            }
        }
        if (tile != null && _player.IsOnFloor())
        {
            // The rider's box rides on its uphill corner. Anchor the spray and
            // both tracks to the sampled surface under the center of the deck.
            float x = _player.Position.X;
            float y = tile.BigDrop ? tile.Basin.StartY : tile.GetGroundYAt(x-tile.Position.X);
            var point = new Vector3(x,1-tile.Position.Y-y,0);
            var at = Plane(point);
            var up = _player.GetFloorNormal();
            var surface = tile.Surface;
            if (_descent > 170)
            {
                float force = Mathf.Clamp(_descent/640,.55f,1.3f);
                _splash = (at,up,surface,force,_time);
                for (int i=0;i<22;i++)
                {
                    var side = up.Orthogonal()*(i%2 == 0 ? 1 : -1);
                    Scatter(at+side*15,side,up,surface,force,impact:true);
                }
            }
            if (moving)
            {
                float speed = Mathf.Clamp(Mathf.Abs(_player.Velocity.X)/440,0,1);
                var back = up.Orthogonal()*Mathf.Sign(_player.Velocity.X);
                float power = .35f+.65f*speed;
                Fan(at+back*13,back,up,surface,power,alpha*power);
                if (surface == FlowSurface.Water)
                    Fan(at-back*15,-back,up,surface,.36f*power,.7f*alpha*power);

                TrackTo(point,surface,back,power);
            }
        }
        DrawTracks(alpha);
        float t = (_time-_splash.Born)/.36f;
        if (_splash.Force > 0 && t < 1)
        {
            float rise = 1-(1-t)*(1-t);
            for (int s=-1;s<=1;s+=2)
            {
                var side = _splash.Up.Orthogonal()*s;
                Fan(_splash.At+side*(14+45*rise),side,_splash.Up,_splash.Surface,
                    _splash.Force*(.48f+.63f*rise),alpha*(1-t*t));
            }
        }
        for (int i=_spray.Count-1;i>=0;i--)
        {
            var p = _spray[i];
            float age = _time-p.Born;
            if (age>=p.Life) { _spray.RemoveAt(i); continue; }
            DrawDrop(p,age,alpha);
        }
    }

    private void TrackTo(Vector3 point,FlowSurface surface,Vector2 back,float spray)
    {
        var start = _lastSkim ?? point;
        if (_lastSurface!=surface || start.DistanceSquaredTo(point)>90*90) start = point;
        // Record world positions by distance, so the grooves stay fixed during
        // a camera move. Ordinary snow already has its own powder spray.
        var step = start.DirectionTo(point)*9;
        while (start.DistanceSquaredTo(point)>=81)
        {
            var end = start+step;
            if (_tracks.Count==160) _tracks.RemoveAt(0);
            _tracks.Add((start,end,surface,_time));
            if (spray>0) Scatter(Plane(end)+back*13,back,_player.GetFloorNormal(),surface,spray);
            start = end;
        }
        _lastSkim = start;
        _lastSurface = surface;
    }

    private void Scatter(Vector2 at,Vector2 side,Vector2 up,FlowSurface surface,float power,bool impact=false)
    {
        float speed = (impact ? _trailRandom.RandfRange(130,338) : _trailRandom.RandfRange(44,162))*power;
        float lift = _trailRandom.RandfRange(85,264)*power;
        float size = _trailRandom.RandfRange(1.1f,3.1f)*power;
        float life = Mathf.Clamp(lift/405,.19f,.48f);
        _spray.Add(new(at,side*speed+up*lift,surface,_time,life,size));
    }

    private void Fan(Vector2 root,Vector2 side,Vector2 up,FlowSurface surface,float size,float alpha)
    {
        if (surface == FlowSurface.Snow)
        {
            if (EmitAt(29))
                Smoke(root,side*122*size+up*112*size,Fade(Powder,.9f*alpha),32*size,.58f,23);
            return;
        }
        if (surface == FlowSurface.Ice)
        {
            Spike(root,root+side*(46*size)+up*4,2.7f*size,Fade(Glacier,alpha));
            if (EmitAt(14)) Smoke(root,side*91+up*57,Fade(Foam,.58f*alpha),15*size,.37f,8);
            return;
        }
        bool hot = surface == FlowSurface.Lava;
        if (EmitAt(hot ? 14 : 22))
            Smoke(root,side*75+up*68,Fade(hot ? Soot : Foam,.59f*alpha),18*size,.42f,hot ? 58 : 17,hot);
        // Layer a broken crest over the thicker sheet. Each tongue leaves
        // the board at a different angle and tears into detached droplets.
        for (int i=0;i<(hot ? 2 : 3);i++)
        {
            float phase = _time*(11+2*i)+i*4+side.X;
            var tip = root+(side*(63-11*i+9*Mathf.Sin(phase))+up*(7+11*i+6*Mathf.Cos(phase)))*size;
            var bend = root.Lerp(tip,.41f)+up*((7+3*i)*size);
            if (hot)
                Sweep(root,bend,tip,(9-i)*size,Fade(Ember,.86f*alpha),.66f,0,6,Brush.Fire);
            else
                Sweep(root,bend,tip,(15-i)*size,Fade(new Color("37bcf4"),alpha),.68f,.38f,6,Brush.Foam);
        }
    }

    private void DrawDrop(Spray p,float age,float alpha)
    {
        float t = age/p.Life;
        float gravity = p.Surface == FlowSurface.Snow ? 240 : 405;
        var center = p.Start+p.Velocity*age+Vector2.Down*(gravity*age*age);
        var velocity = p.Velocity+Vector2.Down*(2*gravity*age);
        float r = p.Size*(1-.53f*t);
        // Keep the helmet visible when the rider catches the forward spray.
        alpha *= (1-t*t)*Mathf.SmoothStep(14,31,center.DistanceTo(RiderPosition));
        switch (p.Surface)
        {
            case FlowSurface.Water:
                Stamp(Brush.Bubble,center,new(r*1.35f,r),Fade(Foam,alpha),velocity.Angle());
                Spike(center,center-velocity*.026f,r*.67f,Fade(Colors.White,.72f*alpha));
                break;
            case FlowSurface.Ice:
                float angle = p.Velocity.Angle()+t*(4+p.Size);
                Crystal(center,Vector2.FromAngle(angle),r*3.7f,r*1.28f,Fade(Glacier,alpha));
                if (p.Size>2.75f && !_settings.ReducedFlash)
                    Glint(center,r*2.4f,Fade(Colors.White,alpha*Mathf.Sin(t*Mathf.Pi)),angle);
                break;
            case FlowSurface.Lava:
                Filament(center-velocity*.068f,center,r,Fade(Ember,alpha));
                Puff(center,r*4,Fade(Ember,.72f*alpha));
                Mote(center,r,Fade(Hot.Lerp(Ember,t),alpha));
                break;
            case FlowSurface.Snow:
                Mote(center,r,Fade(Powder,alpha));
                Puff(center,r*3,Fade(Powder,.64f*alpha));
                break;
        }
    }

    private void DrawTracks(float alpha)
    {
        for (int i=_tracks.Count-1;i>=0;i--)
        {
            var (a,b,surface,born) = _tracks[i];
            bool snow = surface==FlowSurface.Snow;
            float t = (_time-born)/(snow ? 3.2f : .4f);
            if (t>=1) { _tracks.RemoveAt(i); continue; }
            if (Mathf.Abs(a.X-_camera.GlobalPosition.X)>_camera.Size*1.4f) continue;
            bool water = surface == FlowSurface.Water;
            var tint = surface switch
            {
                FlowSurface.Ice => Glacier, FlowSurface.Lava => Gold.Lerp(Ember,t),
                FlowSurface.Snow => new Color("6686b0"), _ => Foam
            };
            float width = water ? 2+3*t : snow ? 7.8f-1.6f*t : 1.7f;
            for (int s=-1;s<=1;s+=2)
            {
                var spread = Vector3.Back*(s*(snow ? 9 : 5+(water ? 14*t : 0)));
                var edge = Vector3.Back*width;
                var ink = Fade(tint,alpha*(1-t*t));
                Quad(a+spread-edge,a+spread+edge,b+spread+edge,b+spread-edge,
                    ink,ink,a.X*.025f,b.X*.025f,new((float)(water ? Brush.Wave : snow ? Brush.Groove : Brush.Ribbon),s));
            }
        }
    }
}
