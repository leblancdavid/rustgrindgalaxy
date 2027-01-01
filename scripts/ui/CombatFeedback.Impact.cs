using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private enum ImpactKind { Metal, Arc, Shard, Spore, Splash, Fire, Rune }
    // Leave space for the health bar and status word above a living target.
    private readonly record struct Impact(ImpactKind Kind, Color Tint, float NumberHeight = 49);

    // Snapshot the material on contact; a lethal strike frees the target before the burst ends.
    private static Impact ImpactFor(EnemyBase enemy)
    {
        if (enemy is BiomeMob mob)
        {
            var kind = mob.Species.Body switch
            {
                MobBody.Wing or MobBody.Rotor or MobBody.Sentry => ImpactKind.Arc,
                MobBody.Crystal or MobBody.Beetle => ImpactKind.Shard,
                MobBody.Bloom or MobBody.Fungus or MobBody.Moth => ImpactKind.Spore,
                MobBody.Bell or MobBody.Ray or MobBody.Serpent or MobBody.Beast => ImpactKind.Splash,
                MobBody.Idol or MobBody.Mask => ImpactKind.Rune,
                MobBody.Cannon => ImpactKind.Fire,
                _ => ImpactKind.Metal
            };
            return new(kind, mob.RobotColors?.Primary ?? new Color(mob.Species.Shell), 17+32*mob.Species.Size);
        }
        return enemy switch
        {
            ShockDrone or DroneEnemy or CombatDroneEnemy or LaserTurret => new(ImpactKind.Arc, enemy.RobotColors?.Primary ?? Colors.Cyan),
            BombBot or SuicideDrone or MineLayer or Grenadier => new(ImpactKind.Fire, enemy.RobotColors?.Primary ?? Ember),
            _ => new(ImpactKind.Metal, enemy.RobotColors?.Primary ?? Gold)
        };
    }

    private readonly record struct Blow(Node2D Victim, Vector2 Point, Vector2 Direction, float Born,
        float Strength, Impact Material, MineralType? Element, bool Blocked, bool Repeat, bool Braced, MineralType? Previous,
        bool ShieldBroken)
    {
        internal bool Guard => Blocked && Victim!=null;
        internal Color FlashColor => Blocked ? Material.Tint : Element==null ? Gold : Tint(Element);
        internal float Life => Guard ? .38f : !Blocked && Element==MineralType.Cinder ? .65f : .52f;
    }
    // The shield and its light travel with the rider. Ricochets, armor sparks
    // and a round vaporized by Heat Screen stay where the collision happened.
    private Vector2 Contact(Blow hit) => hit.Guard ? RiderPosition-hit.Direction*ShieldRadius
        : hit.Blocked ? Plane(MissionView3D.Point(hit.Point))
        : hit.Victim==null ? hit.Point : hit.Point-hit.Direction*7;
    private readonly record struct ImpactChip(Vector2 Position, Vector2 Velocity, float Born, float Life,
        float Spin, float Width, Color Color, bool Ice, bool Spark, bool Bounced);
    private readonly List<Blow> _blows = new();
    internal event System.Action<Node2D,Vector2,MineralType?,float> ArmorStruck;
    private const int ChipLimit = 160;
    private readonly List<ImpactChip> _chips = new(ChipLimit);

    private void AddChip(ImpactChip chip)
    {
        if (_chips.Count==ChipLimit) _chips.RemoveAt(0);
        _chips.Add(chip);
    }

    // Cast debris uses the same wind, deck bounces and cooling as hit debris.
    // Leave room for actual contacts when several sockets fire together.
    private void Shed(Vector2 at, Vector2 direction, Color tint, int count, float speed, bool ice = false)
    {
        if (_settings.ReducedMotion || _chips.Count+count>ChipLimit-24) return;
        float seed = at.X*.037f+at.Y*.021f+_time*3.7f;
        for (int i=0;i<count;i++)
        {
            float f = Mathf.PosMod(seed+i*.618f,1);
            var axis = direction.Rotated((f-.5f)*1.32f);
            var velocity = axis*(speed*(.72f+.33f*Mathf.Sin(seed+i*4)))+Vector2.Up*(39+45*f);
            float width = (ice ? 1.52f : .87f)*(.86f+.52f*f);
            AddChip(new(at,velocity,_time,.22f+.17f*f,9+f*14,width,tint,ice,!ice,false));
        }
    }

    private void OnHullImpact(PlayerController.HullStrike hit)
    {
        _settings.HullPulse(hit);
        if (hit.Through<1 || hit.Braced)
        {
            var color = hit.Guard.HasValue ? Tint(hit.Guard) : hit.Braced ? Gold : Ion;
            var incoming = hit.Round is Vector2 at ? -ShieldEntry(Plane(new(at.X,-at.Y,0)),hit.Direction) : hit.Direction;
            AddImpact(_player,_player.RiderCenter,incoming,null,new(ImpactKind.Metal,color),
                .94f-.53f*hit.Through,blocked:true,shieldBroken:hit.ShieldBroken);
        }
        if (hit.Through<=0) return;
        AddImpact(_player,_player.RiderCenter,hit.Direction,hit.Element,new(ImpactKind.Metal,Ember),
            hit.Through*(_player.IsDead ? 1.32f : 1),lethal:_player.IsDead,braced:hit.Braced);
    }

    // Preserve the collision point until the camera has followed this tick.
    private void OnIntercepted(Vector2 point, Vector2 direction) =>
        AddImpact(null,point,direction,MineralType.Cinder,new(ImpactKind.Fire,Ember),
            .48f,blocked:true);

    internal void BlastParticles(Vector3 center)
    {
        if (_settings.ReducedMotion) return;
        _rider.BlastWave(center);
        var at = Plane(center);
        BlastSmoke(at);
        // Fast embers outrun the tumbling panels, then rain back through the soot.
        for (int i=0;i<10;i++)
        {
            float f = Mathf.PosMod(i*.618f+at.X*.037f+_time,1);
            var axis = Vector2.FromAngle(i*2.4f+f*.7f);
            var v = axis*(127+f*119)+Vector2.Up*81;
            AddChip(new(at+axis*8,v,_time,.32f+.27f*f,0,.7f+f*.55f,Gold,false,true,false));
        }
    }

    // Damage text coalesces rapid hits. Keep a separate, short impulse for each
    // physical strike, including a reflection and its incoming round.
    private void AddImpact(Node2D victim, Vector2 point, Vector2 direction, MineralType? element, Impact material,
        float strength, bool lethal = false, bool periodic = false, bool blocked = false, bool braced = false,
        bool shieldBroken = false)
    {
        direction = direction == Vector2.Zero ? Vector2.Up : direction.Normalized();
        // Start and During can land together. Keep one plume at this contact
        // and give it the stronger kick, even if the second strike was lethal.
        bool repeat = false;
        for (int i=_blows.Count-1;victim!=null && i>=0 && _time-_blows[i].Born<.21f;i--)
        {
            var previous = _blows[i];
            if (previous.Victim!=victim || previous.Element!=element || previous.Blocked!=blocked ||
                direction.Dot(previous.Direction)<.9f) continue;
            if (previous.Born!=_time)
            {
                // Keep each physical impulse, but let the first flash and plume
                // read through sustained fire without covering the target.
                repeat = !lethal && strength<=1;
                break;
            }
            _blows[i] = previous with { Strength = Mathf.Max(strength,previous.Strength),
                ShieldBroken = previous.ShieldBroken || shieldBroken };
            return;
        }
        // Resolve a visual reaction at the hit location, even if the second
        // strike destroyed the hull. Damage and status rolls stay in HitMob.
        MineralType? other = null;
        if (victim is EnemyBase && element!=null && !blocked && !repeat && !periodic && !_settings.ReducedMotion)
            for (int i=_blows.Count-1;i>=0 && _time-_blows[i].Born<.48f;i--)
            {
                var last = _blows[i];
                if (last.Victim!=victim || last.Element==null || last.Blocked) continue;
                if (last.Element!=element && last.Previous==null) other = last.Element;
                break;
            }
        if (_blows.Count == 32) _blows.RemoveAt(0);
        _blows.Add(new(victim,point,direction,_time,strength,material,element,blocked,repeat,braced,other,shieldBroken));
        if (!blocked && !lethal && !repeat)
            ArmorStruck?.Invoke(victim,direction,element,strength);
        if (_settings.ReducedMotion) return;
        int count = periodic || repeat ? 4 : lethal ? 14 : blocked && victim!=null ? 6 : 9;
        var start = Contact(_blows[^1]);
        if (other is MineralType.Cinder or MineralType.Azure && element is MineralType.Cinder or MineralType.Azure)
            for (int i=-1;i<=1;i++)
                Smoke(start,new Vector2(59*i,-72+13*i),new("cdeefe"),16,.48f,54);
        if (!blocked) ContactSmoke(start,direction,element,material.Kind,repeat ? .68f : strength);
        else if (victim==null) Smoke(start,Vector2.Up*37-direction*46,Ash,12,.39f,29,true);
        for (int i=0;i<count;i++)
        {
            // Vary spread without consuming gameplay RNG.
            float f = Mathf.PosMod(point.X*.017f+i*.618f+_time*.37f,1);
            var axis = direction.Rotated((f-.5f)*3.3f);
            if (blocked || i%3==0) axis = -axis;
            var v = (axis*(74+f*107)+Vector2.Up*(59+i*3))*strength;
            bool ice = !blocked && (element == MineralType.Azure || material.Kind == ImpactKind.Shard && i%3==0);
            bool spark = !ice && (blocked || i%2==0 || material.Kind == ImpactKind.Metal && i%3!=0);
            var color = blocked ? material.Tint : ice ? Tint(MineralType.Azure) : !spark ? material.Tint :
                element is null or MineralType.Cinder ? Gold : Tint(element);
            AddChip(new(start,v,_time,.33f+f*.26f,7+f*11,
                (ice ? 2.9f : spark ? 1.09f : 1.95f)*strength*(.78f+.53f*f),color,ice,spark,false));
        }
    }

    internal Vector2 Reaction(Node2D victim)
    {
        if (_settings.ReducedMotion) return default;
        Vector2 total = default;
        foreach (var hit in _blows)
        {
            if (hit.Victim != victim || hit.Blocked || hit.Braced) continue;
            float age = _time-hit.Born;
            // Patrols give way, plant and recover once. A continuing stream
            // nudges an already braced target instead of restarting the swing.
            float push = victim is EnemyBase
                ? Mathf.SmoothStep(0,.045f,age)*(1-Mathf.SmoothStep(.058f,.25f,age))*(hit.Repeat ? .41f : 1)
                : 1.62f*Mathf.Exp(-12*age)*Mathf.Sin(35*age);
            total += hit.Direction*(push*hit.Strength);
        }
        if (victim is EnemyBase enemy) total *= 1-.67f*enemy.KnockbackResistance;
        return total.LimitLength(1.22f);
    }

    private void AgeImpacts(float dt)
    {
        for (int i=_blows.Count-1;i>=0;i--)
            if (_time-_blows[i].Born>=_blows[i].Life ||
                _blows[i].Guard && RiderPosition.DistanceSquaredTo(_blows[i].Point)>220*220) _blows.RemoveAt(i);
        if (_settings.ReducedMotion) _chips.Clear();
        if (_chips.Count == 0) return;
        var tiles = _player.GetParentOrNull<World>()?.ActiveLevel.TileGenerator.ActiveTiles;
        for (int i=_chips.Count-1;i>=0;i--)
        {
            var chip = _chips[i];
            if (_time-chip.Born>=chip.Life) { _chips.RemoveAt(i); continue; }
            var velocity = chip.Velocity+new Vector2(RideWeather.Wind*.3f,620)*dt;
            var p = chip.Position+(chip.Velocity+velocity)*(.5f*dt);
            int index = Mathf.FloorToInt(p.X/MissionRoute.Width);
            if (velocity.Y>0 && tiles!=null && index>=0 && index<tiles.Count)
            {
                var tile = tiles[index];
                var basePoint = tile.GlobalPosition;
                float y = tile.GetGroundYAt(p.X-basePoint.X);
                if (y!=-1 && p.Y>=basePoint.Y+y && chip.Position.Y<=basePoint.Y+y+4)
                {
                    if (chip.Bounced) { _chips.RemoveAt(i); continue; }
                    p.Y = basePoint.Y+y-1;
                    velocity *= new Vector2(.68f,-.39f);
                    if (!chip.Spark) Smoke(p,velocity*.38f,Fade(chip.Ice ? Ion : Dust,.43f),6,.21f,11);
                    chip = chip with { Bounced = true };
                }
            }
            _chips[i] = chip with { Position = p, Velocity = velocity };
        }
    }

    private void LightImpacts(CombatLighting lights)
    {
        foreach (var hit in _blows)
        {
            // Safety Net holds the rider upright. Keep the light on the brace
            // instead of merging it into the brighter hull sparks underneath.
            if (hit.Braced) continue;
            float energy = (1-Mathf.SmoothStep(.02f,.32f,_time-hit.Born))*hit.Strength*(hit.Repeat ? 3.9f : 6.8f);
            lights.Offer(Point(Contact(hit)),hit.FlashColor,hit.Guard ? 61 : 83,energy);
        }
        // A ricochet can reach the ground well after the initial flash.
        // Use one local pool per cluster, with no separate particle timers.
        foreach (var chip in _chips)
        {
            if (!chip.Spark || !chip.Bounced) continue;
            float heat = 1-Mathf.SmoothStep(.38f,1,(_time-chip.Born)/chip.Life);
            lights.Offer(Point(chip.Position),chip.Color,37,2.1f*heat);
        }
    }

    private void DrawImpacts()
    {
        float opacity = _settings.ReducedFlash ? .43f : 1;
        foreach (var chip in _chips)
        {
            float age = _time-chip.Born;
            float fade = opacity*(1-Mathf.SmoothStep(.35f,1,age/chip.Life));
            var tint = Fade(chip.Color,fade);
            var p = chip.Position;
            if (chip.Spark)
            {
                // Trace back along the ballistic arc. A spark cools from the tail
                // first and contracts to a bead when it skips across the deck.
                float span = Mathf.Min(age,chip.Bounced ? .021f : .079f);
                var tail = p-chip.Velocity.LimitLength(260)*span+Vector2.Down*(310*span*span);
                var cold = chip.Color==Gold ? Ember : chip.Color.Darkened(.38f);
                var glow = Fade(chip.Color.Lerp(cold,age/chip.Life),fade);
                Filament(tail,p,chip.Width*(1.24f-.48f*age/chip.Life),glow);
            }
            else
            {
                var axis = Vector2.FromAngle(chip.Spin*(1+age));
                float width = chip.Width*(.45f+.55f*Mathf.Abs(Mathf.Sin(chip.Spin*age+.4f)));
                if (chip.Ice) Crystal(p,axis,chip.Width*3.4f,width,tint);
                else
                {
                    var edge = axis.Orthogonal()*width;
                    var end = p+axis*chip.Width*2;
                    Strip(p,end,edge,edge*.58f,tint.Darkened(.63f),tint);
                    Strip(p+edge,end+edge*.58f,edge*.27f,edge*.21f,Fade(Hot,fade),tint);
                }
            }
        }
        foreach (var hit in _blows)
        {
            float age = _time-hit.Born;
            float t = _settings.ReducedMotion ? .31f : age/hit.Life;
            float fade = opacity*(1-Mathf.SmoothStep(.045f,hit.Life,age));
            var point = Contact(hit);
            if (hit.Guard)
            {
                DrawGuard(hit,point,t,fade);
                continue;
            }
            if (hit.Victim==_player) fade *= hit.Strength;
            var tint = Fade(hit.FlashColor,fade);
            if (hit.Blocked)
            {
                Crescent(point,-hit.Direction,2,16+6*t,6,tint);
                Crescent(point,-hit.Direction,3+9*t,11+14*t,2,Fade(Hot,fade*(1-t)));
                Stamp(Brush.Flash,point,new(12,20),tint,hit.Direction.Angle());
                continue;
            }
            // A short, directional contact opens onto the mineral reaction.
            // The carrier metal should still show through the secondary flare.
            float burst = opacity*(hit.Repeat ? .36f : 1)*(1-Mathf.SmoothStep(.012f,.123f,age));
            if (burst>0)
            {
                float scale = hit.Strength*(_settings.ReducedMotion ? .58f : 1);
                Stamp(Brush.Flash,point,new Vector2(23,14)*scale,Fade(tint,burst),
                    hit.Direction.Angle()+.24f*Mathf.Sin(point.X),hit.Born);
                if (!_settings.ReducedMotion)
                {
                    float front = 1-Mathf.Pow(1-age/.123f,3);
                    Crescent(point,hit.Direction,(3+11*front)*scale,(7+16*front)*scale,
                        (5-3*front)*scale,Fade(tint,.81f*burst));
                    Crescent(point,-hit.Direction,10*front*scale,17*front*scale,1.45f*scale,Fade(tint,.78f*burst));
                }
            }
            if (!hit.Repeat) DrawMaterial(point,hit,age);
            if (hit.Element == null || _settings.ReducedMotion) continue;
            Vector2 attached = point;
            if (IsInstanceValid(hit.Victim))
            {
                var current = hit.Victim == _player ? RiderPosition : PlayerController.AimPoint((EnemyBase)hit.Victim);
                if (current.DistanceSquaredTo(hit.Point)<160*160) attached += current-hit.Point;
            }
            if (hit.Previous is { } other && t<.81f)
            {
                var first = Fade(Tint(other),fade);
                for (int side=-1;side<=1;side+=2)
                {
                    var axis = Vector2.FromAngle(side*2.4f*t+hit.Direction.Angle())*side;
                    var rim = axis.Orthogonal()*side;
                    var a = attached+axis*(13+23*t);
                    var b = attached-axis*(13+23*t);
                    var color = side<0 ? first : tint;
                    if (other==MineralType.Solar || hit.Element==MineralType.Solar)
                        Lightning(a,attached+rim*28,.71f,color,Fade(Hot,fade));
                    else if (other==MineralType.Umbra || hit.Element==MineralType.Umbra)
                        Sweep(a,attached+rim*56,attached,4*(1-t),color);
                    else
                    {
                        Sweep(a,attached+rim*(52+13*t),b,2.2f,color);
                        Glint(a,9*(1-t),color,t*5);
                    }
                }
            }
            int count = hit.Element==MineralType.Cinder ? (hit.Repeat ? 1 : 3) : (hit.Repeat ? 2 : 4);
            var entry = -hit.Direction;
            if (hit.Element==MineralType.Umbra)
                Stamp(Brush.Vortex,attached,new Vector2(19,15)*(1-.63f*t),tint,entry.Angle(),t);
            if (hit.Element==MineralType.Lumen)
                Stamp(Brush.Optical,attached,new Vector2(42,16)*(1-.48f*t),Fade(tint,fade*(1-t)*.68f),entry.Angle()-.27f);
            for (int i=0;i<count;i++)
            {
                var axis = entry.Rotated(i*1.57f+.27f*Mathf.Sin(hit.Born+i*7)+.48f);
                var p = attached+axis*(9+hit.Strength*5+t*10);
                switch (hit.Element)
                {
                    case MineralType.Cinder:
                        // Narrow tongues peel off the struck side, leaving the
                        // silhouette clear as the armor gives way underneath.
                        p = attached+entry.Rotated((i-1)*.88f)*(7+hit.Strength*3)+Vector2.Up*(t*(11+t*15));
                        float sway = Mathf.Sin(17*t+i*2.4f)*5;
                        var wind = new Vector2(RideWeather.Wind*.06f+sway,-6*t);
                        var tip = p+wind+Vector2.Up*(15+i*3)+entry*(4+i*2)*(1-t);
                        var bend = p+new Vector2(-sway,-4-7*t)+entry*10;
                        Sweep(p+Vector2.Down*2,bend,tip,6*(1-t),Fade(tint,fade*.9f),.35f,0,9,Brush.Fire);
                        Sweep(p,p.Lerp(bend,.58f),p.Lerp(tip,.61f),1.45f*(1-t),Fade(Hot,fade*.57f),0,0,5);
                        var coal = tip+Vector2.Up*17*t+Vector2.Right*sway*.52f;
                        Spike(coal,coal+new Vector2(-sway*.34f,6),1.1f,Fade(Gold,fade));
                        Mote(coal,1,Fade(Hot,fade));
                        break;
                    case MineralType.Azure:
                        float length = (12+i%3*4)*(1-.74f*t);
                        Crystal(p,axis,length,4.1f*(1-t),tint);
                        Crystal(p+axis*4,axis.Rotated(.61f),length*.62f,2.3f*(1-t),tint);
                        break;
                    case MineralType.Verdant:
                        var splash = entry.Rotated((i-1.5f)*.95f);
                        var bubble = attached+splash*(10+(14+i*5)*Mathf.Sqrt(t))
                            +new Vector2(Mathf.Sin(t*6+i)*4,-38*t*t);
                        float pop = Mathf.SmoothStep(.27f+i*.095f,.49f+i*.095f,t);
                        if (t<.32f)
                            Sweep(attached+splash*5,p.Lerp(bubble,.52f),bubble,3.8f*(1-t/.32f),tint,.24f,.51f,6);
                        float radius = (4+i%3*1.7f)*(1+.28f*pop);
                        Stamp(Brush.Bubble,bubble,Vector2.One*radius,Fade(tint,fade*(1-pop)));
                        Stamp(Brush.Bubble,bubble+splash*(radius+2+8*pop),Vector2.One*(2.4f-pop),tint);
                        break;
                    case MineralType.Solar:
                        var kink = p+axis*6+axis.Orthogonal()*(i%2==0 ? 6 : -6);
                        var end = p+axis*(16+6*Mathf.Sin(3*i+hit.Born));
                        Lightning(p-axis*5,kink,.44f,tint,Fade(Hot,fade));
                        Lightning(kink,end,.36f,tint,Fade(Hot,fade));
                        Lightning(kink,kink+axis.Rotated(1.1f)*12,.24f,tint,Fade(Hot,.67f*fade));
                        break;
                    case MineralType.Lumen:
                        var ray = p+axis*t*27;
                        Stamp(Brush.Optical,ray,new Vector2(15-i,6)*(1-t),tint,axis.Angle()+.17f*t);
                        Filament(ray-axis*(11+7*t),ray,1.1f*(1-t),tint);
                        break;
                    case MineralType.Umbra:
                        var inward = axis.Rotated(2*t);
                        var edge = attached+inward*(42-32*t);
                        var turn = attached+inward.Rotated(-.85f)*(39-26*t);
                        var lip = attached+inward.Rotated(-1.75f)*(12-7*t);
                        Sweep(edge,turn,lip,3.8f*(1-t),Fade(tint,.82f*fade),0,.28f);
                        Sweep(edge,turn,lip,1.6f*(1-t),Fade(Ink,.86f*fade),0,.39f);
                        break;
                }
            }
        }
    }

    private void Crystal(Vector2 p,Vector2 axis,float length,float width,Color color)
    {
        var half = axis.Orthogonal()*width;
        Paint(p-axis*(length*.44f),p,default,half,color.Darkened(.31f),color,Brush.Crystal,0,.36f);
        Paint(p,p+axis*length,half,default,color,Fade(Colors.White,color.A),Brush.Crystal,.36f,1);
    }

    private void DrawMaterial(Vector2 point, Blow hit, float age)
    {
        var impact = hit.Material;
        float t = age / (impact.Kind == ImpactKind.Spore ? .38f : .26f);
        if (t >= 1) return;
        float size = hit.Strength*(_settings.ReducedMotion ? .58f : .67f);
        float fade = (1 - t * t)*(_settings.ReducedFlash ? .46f : 1);
        if (hit.Element!=null && !_settings.ReducedMotion) fade *= .52f;
        if (_settings.ReducedMotion) t = .36f;
        var tint = Fade(impact.Tint, fade);
        var core = Fade(Hot, fade);
        if (!_settings.ReducedFlash && age < .07f) Mote(point, 4 * size * (1 - age / .07f), Hot);
        int count = impact.Kind == ImpactKind.Arc ? 5 : impact.Kind == ImpactKind.Rune ? 6 :
            impact.Kind == ImpactKind.Metal ? 7 : 10;
        for (int i = 0; i < count; i++)
        {
            var dir = Vector2.FromAngle(i * Mathf.Tau / count + point.X*.37f);
            var edge = point + dir * size * (5 + (i % 3 + 2) * 9 * t);
            float width = size * (1 - t);
            switch (impact.Kind)
            {
                case ImpactKind.Arc:
                    var tip = edge + dir * 15;
                    float phase = _settings.ReducedMotion || _settings.ReducedFlash ? 0 : Mathf.Floor(age * 12);
                    var bend = point.Lerp(tip, .55f) + dir.Orthogonal() * (8 * Mathf.Sin(i + phase));
                    Beam(point, bend, tint, 4 * width);
                    Beam(bend, tip, core, 2 * width);
                    Mote(tip, 3 * width, tint);
                    break;
                case ImpactKind.Shard:
                    Crystal(edge,dir.Rotated(t*(i%2==0 ? 2 : -2)),14*width,3*width,tint);
                    break;
                case ImpactKind.Spore:
                    edge += new Vector2(6 * Mathf.Sin(t * 5 + i), -23 * t * t);
                    Stamp(Brush.Bubble,edge,Vector2.One*((i%3+4)*size),tint);
                    break;
                case ImpactKind.Splash:
                    edge.Y += 32 * t * t - 12 * t;
                    Stamp(Brush.Bubble,edge,Vector2.One*((4+i%3)*width),tint);
                    Spike(edge, edge - dir * 12 * width, 2 * width, tint);
                    break;
                case ImpactKind.Fire:
                    edge.Y -= 18 * t;
                    Sweep(edge,edge+dir*11,edge+Vector2.Up*24*width,7*width,
                        Fade(Ember,fade),0,0,6,Brush.Fire);
                    Mote(edge, 3 * width, core);
                    break;
                case ImpactKind.Rune:
                    var vertex = dir.Rotated(t) * size * (10 + 25 * t);
                    Beam(point + vertex, point + vertex.Rotated(Mathf.Tau / count), tint, 3 * width);
                    Mote(point + vertex, 3 * width, core);
                    break;
                default:
                    // Steel spits a fan of hot filings back along the entry side.
                    var axis = -hit.Direction.Rotated((i-3)*.46f+.14f*Mathf.Sin(i*13+point.X));
                    var root = point+axis*(4+24*t)*size;
                    var end = root+axis*(i%2==0 ? 27 : 12)*width;
                    Filament(root,end+Vector2.Down*(16*t*t),1.9f*width,Fade(Gold,fade));
                    break;
            }
        }
    }
}
