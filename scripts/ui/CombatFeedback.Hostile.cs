using Godot;
using System.Collections.Generic;

public partial class CombatFeedback
{
    private static readonly Color Hostile = new("ff5039");
    private readonly List<ProjectileModel> _tracers = new();
    private readonly List<(Vector2 Point, Vector2 Axis, float T)> _sparks = new();
    private readonly List<(Vector2 Point, Vector2 Axis, float Power, bool Punch)> _lunges = new();
    private readonly List<(Vector2 Point, Vector2 Axis, float Born, BulletProjectile Shot)> _muzzles = new();
    private readonly List<(Vector2 From, Vector2 Point, float Radius, float Born, bool Press)> _areas = new();

    private void BeginHostileFrame()
    {
        _sparks.Clear();
        _tracers.Clear();
        _lunges.Clear();
        for (int i=_muzzles.Count-1;i>=0;i--)
            if (_time-_muzzles[i].Born>=.16f) _muzzles.RemoveAt(i);
        for (int i=_areas.Count-1;i>=0;i--)
            if (_time-_areas[i].Born>=.36f) _areas.RemoveAt(i);
    }

    internal void ReleaseArea(EnemyBase source, Vector2 center, float radius)
    {
        _areas.Add((source.GlobalPosition,center,radius,_time,source is CombatDroneEnemy));
    }

    internal void Spark(Vector2 point, Vector2 axis, float progress) => _sparks.Add((point,axis,progress));

    internal void TrackAttack(EnemyBase enemy, Node3D model, CombatLighting lights)
    {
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
                var hand = ((PatrolRig)model).Arm.ToGlobal(new(4,-11,3));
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
            if (!_settings.ReducedMotion) shell.Fire();
        }
        else if (model is OrdnanceRig gunner)
        {
            int side = axis.X*model.GlobalBasis.X.X>0 ? 1 : 0;
            port = gunner.Pods[side].ToGlobal(new(0,-2,6));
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
            lights.Offer(Point(area.Point),Hostile,area.Radius+42,4*(1-Mathf.SmoothStep(.04f,.36f,_time-area.Born)));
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
        foreach (var (from,center,radius,born,press) in _areas)
        {
            float age = (_time-born)/.36f;
            if (age>=1) continue;
            float t = still ? .45f : age;
            var tint = Fade(Hostile,alpha*(1-age*age));
            if (press)
            {
                for (int s=-1;s<=1;s+=2)
                {
                    var edge = center+Vector2.Right*radius*s;
                    Sweep(from,edge+Vector2.Up*112,edge,9,tint,.32f,.6f);
                    Crescent(edge,Vector2.Up,6,23,6,Fade(Hot,tint.A));
                }
            }
            else if (from.DistanceSquaredTo(center)>4)
                Stream(from,center,Vector2.Up*44,3,tint,1-(1-t)*(1-t));
            Erupt(center,radius,t,tint,false);
        }
    }
}
