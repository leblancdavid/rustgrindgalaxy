using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private static readonly Color Hostile = new("ff5039");
    private readonly List<ProjectileModel> _tracers = new();
    private readonly List<(Vector2 Point, Vector2 Axis, float T)> _sparks = new();
    private readonly List<(Vector2 Point, Vector2 Axis, float Power, bool Punch)> _lunges = new();
    private readonly List<(Vector2 Point, Vector2 Axis, float Born, BulletProjectile Shot)> _muzzles = new();
    private readonly List<(Vector2 From, Vector2 Point, float Radius, float Born, int Pattern, Rect2 Zone)> _areas = new();
    private readonly List<(Vector2 Port, Vector2 End, Color Tint,float Charge)> _engines = new();

    private void BeginHostileFrame()
    {
        _sparks.Clear();
        _tracers.Clear();
        _lunges.Clear();
        _engines.Clear();
        for (int i=_muzzles.Count-1;i>=0;i--)
            if (_time-_muzzles[i].Born>=.16f) _muzzles.RemoveAt(i);
        for (int i=_areas.Count-1;i>=0;i--)
            if (_time-_areas[i].Born>=.36f) _areas.RemoveAt(i);
    }

    internal void ReleaseArea(EnemyBase source, Vector2 center, float radius)
    {
        // Each lane releases once at its lower midpoint. Keep its original
        // height too: the shears must leave the deck clear even after release.
        if (source is CombatDroneEnemy { IsWarden:true } boss)
            foreach (var zone in boss.StrikeZones)
                if (zone.GetCenter().X == center.X)
                {
                    _areas.Add((source.GlobalPosition,center,radius,_time,boss.StrikePattern,zone));
                    var color = StrikeTint(boss.StrikePattern);
                    for (int i=-1;i<=1;i++)
                    {
                        var at = center+Vector2.Right*(i*radius*.72f);
                        Shed(Plane(MissionView3D.Point(at)),new(i*.5f,-1),color,4,134,ice:boss.StrikePattern==1);
                    }
                    return;
                }
        _areas.Add((source.GlobalPosition,center,radius,_time,-1,default));
        if (source is BiomeMob { RailPatrol:true } guard) PatrolBurst(guard,center,Vector2.Zero);
    }

    // Leave the red danger outline intact. Only the material thrown out by
    // the blast comes from the biome, including the two flying attack pods.
    private static Chip PatrolChip(Biome zone) => zone switch
    {
        Biome.IceFjord or Biome.Mountain => Chip.Ice,
        Biome.Wildwood or Biome.Jungle or Biome.Hills => Chip.Leaf,
        Biome.SunDunes or Biome.Desert or Biome.Barrens or Biome.Ruins or Biome.Asteroid => Chip.Rock,
        Biome.Caldera or Biome.GunDeck or Biome.Hangar => Chip.Filing,
        Biome.Abyss or Biome.Caves or Biome.Underwater => Chip.Shard,
        _ => Chip.Arc
    };

    private void PatrolBurst(BiomeMob guard,Vector2 at,Vector2 axis)
    {
        if (_settings.ReducedMotion) return;
        var chip = PatrolChip(guard.GuardedTile.Zone);
        int count = axis==Vector2.Zero ? 10 : 5;
        for (int j=0;j<count;j++)
        {
            var direction = axis==Vector2.Zero ? Vector2.FromAngle(Mathf.Tau*j/count) : axis.Rotated((j-2)*.39f);
            var speed = direction*(84+29*(j%4))+Vector2.Up*38;
            _trail.Add((at,speed,_time,chip==Chip.Arc ? .13f : .28f,chip,guard.PatrolAccent,0));
        }
    }

    internal void Spark(Vector2 point, Vector2 axis, float progress) => _sparks.Add((point,axis,progress));

    internal void TrackAttack(EnemyBase enemy, Node3D model, CombatLighting lights)
    {
        if (enemy is BiomeMob { RailPatrol:true, CurrentHealth:>0 } guard && _camera.IsPositionInFrustum(model.Position))
        {
            var shell = model.GetChild<MobShell>(0);
            var accent = guard.PatrolAccent;
            if (!guard.Grinding && !_settings.ReducedMotion)
            {
                // Both pods are fixed to the turning shell. Trail in the direction
                // of the previous motion even when the interceptor flies backward.
                for (int s=-1;s<=1;s+=2)
                {
                    var nozzle = shell.ToGlobal(new(-17,3,10*s));
                    var port = Plane(nozzle);
                    var end = Plane(nozzle-14*shell.GlobalBasis.X)-guard.Velocity*.13f;
                    _engines.Add((port,end,accent,guard.Lunging ? 1 : guard.Charge));
                }
            }
            if (guard.Telegraphing && !_settings.ReducedFlash)
                lights.Offer(shell.GlobalPosition,accent,62,3.5f*guard.Charge);
            if (guard.Charge>.12f && !_settings.ReducedMotion && EmitAt(26))
            {
                var edge = Vector2.FromAngle(_time*17)*22;
                var p = Plane(shell.GlobalPosition);
                _trail.Add((p+edge,-edge*6,_time,.16f,PatrolChip(guard.GuardedTile.Zone),accent,0));
            }
            if (guard.Lunging && EmitAt(12)) PatrolBurst(guard,Plane(shell.GlobalPosition),-guard.Velocity.Normalized());
        }
        // Damaged hulls vent through a seam above the engine. Leave the optic
        // and the approaching attack clear while a warning is active.
        if (enemy.CurrentHealth>0 && enemy.CurrentHealth<=enemy.MaxHealth*.28f && !enemy.Telegraphing &&
            EmitAt(6,enemy.GetInstanceId()%11*.09f) && _camera.IsPositionInFrustum(model.Position))
        {
            var port = model.ToGlobal(new(-6,enemy is RaiderEnemy ? 19 : 6,-3));
            Smoke(Plane(port),new(-12,-32),Fade(Soot,.74f),12,.67f,35,true);
        }
        switch (enemy)
        {
            case RaiderEnemy { Strike: >0 } raider:
                var hand = ((PatrolRig)model).Knuckles(raider.LookDirection);
                _lunges.Add((Plane(hand),Vector2.Right*raider.LookDirection,raider.Strike,true));
                break;
            case BiomeMob { Lunging:true } mob:
                var axis = mob.Velocity.Normalized();
                if (axis!=Vector2.Zero)
                    _lunges.Add((Plane(model.Position)+axis*mob.Species.Size*12,axis,mob.Species.Size,false));
                break;
            case BombBot { FuseRemaining: >=0 } bot when !_settings.ReducedFlash:
                lights.Offer(model.Position,Hostile,82,2.7f*(1-bot.FuseRemaining/Mathf.Max(.01f,bot.SelfDestructTimer)));
                break;
        }
    }

    internal void Fire(BulletProjectile shot, Node3D model)
    {
        var axis = shot.TravelDirection;
        Vector3 port;
        if (shot.Shooter is BiomeMob mob)
        {
            var shell = model.GetChild<MobShell>(0);
            port = shell.Muzzle(mob.Species.Body,axis);
            if (mob.RailPatrol) PatrolBurst(mob,Plane(port),axis);
            if (!_settings.ReducedMotion) shell.Fire();
        }
        else if (model is OrdnanceRig gunner)
        {
            int side = axis.X*model.GlobalBasis.X.X>0 ? 1 : 0;
            port = gunner.Lenses[side].GlobalPosition;
            if (!_settings.ReducedMotion) gunner.Kick[side] = 1;
        }
        else
        {
            port = model.ToGlobal(new(1,0,11));
            if (model is PatrolRig scout && !_settings.ReducedMotion) scout.Kick = 1;
        }
        _muzzles.Add((Plane(port),axis,_time,shot));
        Smoke(Plane(port),axis*67+Vector2.Up*28,Fade(Ash,.72f),shot.ArcGravity!=0 ? 17 : 10,.41f,32,true);
    }

    internal void Trace(ProjectileModel model, BulletProjectile shot, CombatLighting lights)
    {
        if (model.Samples>1) _tracers.Add(model);
        if (shot.ArcGravity!=0 && EmitAt(22))
            Smoke(Plane(model.Position)-shot.TravelDirection*4,-shot.TravelDirection*14,Fade(Soot,.65f),10,.36f,22,true);
        if (!_settings.ReducedFlash && shot.Shooter!=null)
            lights.Offer(model.Position,model.Tail,59,shot.ArcGravity!=0 ? 3.1f : 1.85f);
    }

    private void LightHostile(CombatLighting lights)
    {
        foreach (var m in _muzzles)
            lights.Offer(Point(m.Point),Hostile,76,5.2f*(1-Mathf.SmoothStep(0,.19f,_time-m.Born)));
        foreach (var area in _areas)
            lights.Offer(Point(area.Point),StrikeTint(area.Pattern),area.Radius+42,4*(1-Mathf.SmoothStep(.04f,.36f,_time-area.Born)));
    }

    private void DrawFlightPath(ProjectileModel round, float alpha)
    {
        var path = round.History;
        var last = path[0];
        var half = path[0].DirectionTo(path[1]).Orthogonal()*3;
        var edge = Fade(round.Tail,alpha*.85f);
        var core = Fade(Hot,alpha);
        var fork = last;
        float phase = _settings.ReducedFlash ? 0 : _time*9;
        for (int i=1;i<round.Samples;i++)
        {
            var side = path[i-1].DirectionTo(path[i]).Orthogonal();
            // On the return leg the tangent flips. Keep the two edges in
            // the same order so the strip doesn't cross itself at the turn.
            if (side.Dot(half)<0) side = -side;
            for (int step=1;step<=2;step++)
            {
                float part = step*.5f;
                float u = (i-1+part)/(round.Samples-1);
                var center = path[i-1].Lerp(path[i],part);
                float wave = Mathf.Sin(u*7.5f-phase)*u;
                var p = center+side*(wave*(round.Coils ? 4.5f : 2.1f));
                var next = side*((1-u)*(3+u*1.5f));
                // Both edges and colors meet at each sample, including the hot center.
                var tint = Fade(round.Tail,alpha*.85f*(1-u*u));
                var thread = Fade(Hot.Lerp(round.Tail,u),alpha*(1-u));
                float u0 = (i-1+part-.5f)/(round.Samples-1);
                Paint(last,p,half*1.37f,next*1.37f,edge,tint,Brush.Ribbon,1-u0,1-u);
                Strip(last,p,half*.36f,next*.36f,core,thread);
                if (round.Coils)
                {
                    var other = center-side*(wave*5);
                    Strip(fork,other,half*.46f,next*.46f,edge,tint);
                    fork = other;
                }
                last = p;
                half = next;
                edge = tint;
                core = thread;
            }
        }
    }

    private void DrawHostile()
    {
        float alpha = _settings.ReducedFlash ? .49f : 1;
        bool still = _settings.ReducedMotion;
        foreach (var (port,end,color,charge) in _engines)
        {
            var turn = port.Lerp(end,.58f)+Vector2.Up*4;
            Sweep(port,turn,end,4+charge*3,Fade(color,.78f*alpha),1);
            Sweep(port,turn,port.Lerp(end,.77f),1.8f,Fade(Hot,alpha),1);
        }
        foreach (var round in _tracers) DrawFlightPath(round,alpha);
        foreach (var (point,axis,born,shot) in _muzzles)
        {
            float age = (_time-born)/.16f;
            float fade = (1-age)*alpha;
            if (fade<=0) continue;
            var hot = Fade(Hot,fade);
            var tint = Fade(Hostile,fade);
            Puff(point,14,tint);
            Stamp(Brush.Flash,point,new(22,12),tint,axis.Angle());
            Glint(point,11,hot,axis.Angle());
            if (still) continue;
            if (IsInstanceValid(shot))
            {
                var end = Plane(new(shot.GlobalPosition.X,-shot.GlobalPosition.Y,0));
                Sweep(point,point+axis*17,end,4,tint,.9f);
            }
            for (int s=-1;s<=1;s+=2)
                Sweep(point,point+axis*13+axis.Orthogonal()*8*s,point+axis*(19+age*11),4,hot,.5f,0,5);
        }
        foreach (var (point,axis,progress) in _sparks)
        {
            var tint = Fade(Gold,alpha*(1-progress));
            float t = still ? .36f : progress;
            if (EmitAt(10)) Smoke(point,axis*43+Vector2.Up*24,Fade(Ash,.67f),11,.42f,24,true);
            Stamp(Brush.Flash,point,new(18,12),tint,axis.Angle());
            for (int j=-2;j<=2;j++)
            {
                var v = axis.Rotated(j*.67f);
                var tip = point+v*((j%2==0 ? 19 : 13)*t);
                Filament(tip-v*(1-t)*11,tip,1.22f,tint);
            }
            Puff(point,10,tint);
        }
        foreach (var (point,axis,power,punch) in _lunges)
        {
            var tint = Fade(Hostile,alpha*Mathf.Min(1,power));
            Crescent(point,axis,punch ? 5 : 3,17*power,5,tint);
            if (still) continue;
            for (int s=-1;s<=1;s+=2)
            {
                var side = axis.Orthogonal()*s;
                Sweep(point,point+side*19,point-axis*(punch ? 16 : 42)*power+side*12,3,tint);
            }
        }
        if (IsInstanceValid(_boss) && _boss is { PressWarning:true, Engaged:true, ShowArena:true } && !_player.IsDead)
            foreach (var zone in _boss.StrikeZones)
                DrawStrike(zone,_boss.StrikePattern,still ? .65f : _boss.PressProgress,false,alpha);
        foreach (var (from,center,radius,born,pattern,zone) in _areas)
        {
            float age = (_time-born)/.36f;
            if (age>=1) continue;
            float t = still ? .45f : age;
            var tint = Fade(Hostile,alpha*(1-age*age));
            if (pattern>=0)
            {
                DrawStrike(zone,pattern,still ? 0 : t,true,tint.A);
                continue;
            }
            if (from.DistanceSquaredTo(center)>4)
                Stream(from,center,Vector2.Up*44,3,tint,1-(1-t)*(1-t));
            Erupt(center,radius,t,tint,false);
        }
    }
}
