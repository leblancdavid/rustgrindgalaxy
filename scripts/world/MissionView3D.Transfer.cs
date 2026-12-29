using Godot;

public partial class MissionView3D
{
    private MissionTransfer? _shuttle;
    private float _arrival, _extraction, _intro;
    private bool _metGuardian;
    private Vector3 _defeatCenter;
    private float _defeatTime = 1;
    private bool _beamingUp;

    internal void BeamUp()
    {
        var beam = _models.SignalBeam(_rider.Position + new Vector3(0,-26,15));
        beam.Name = "TugBeam";
        beam.Scale = new(5,1,1);
        beam.SetInstanceShaderParameter("dim",_preferences.ReducedFlash);
        AddChild(beam);
        CreateTween().TweenMethod(Callable.From<float>(age =>
        {
            beam.SetInstanceShaderParameter("age",age);
            _beamingUp = age > .10f;
        }),0f,.6f,.6);
    }

    // No elapsed time is taken from the controller, even on timed routes.
    // Frame the handoff while the existing landing/results prompt is active.
    private void FrameMission(float dt,CombatDroneEnemy? boss,bool playing,ref Vector3 target,ref float zoom)
    {
        if (_shuttle==null) return;
        bool steady = _preferences.ReducedMotion;
        if (_world.IsMissionComplete())
        {
            _extraction += dt;
            _shuttle.Handoff(_rider.Position,_extraction,true,_preferences);
            if (!steady)
            {
                float ease = Mathf.SmoothStep(0,1.15f,_extraction);
                target = target.Lerp(_rider.Position+new Vector3(21,39,-5),ease);
                zoom = -51*ease;
            }
            return;
        }
        if (playing) _arrival += dt;
        if (_defeatTime<.9f)
        {
            if (playing) _defeatTime += dt;
            if (!steady && !_world.Player.IsDead)
            {
                float focus = 1-Mathf.SmoothStep(.3f,.9f,_defeatTime);
                var center = _rider.Position+((_defeatCenter-_rider.Position)*.55f).LimitLength(115);
                target = target.Lerp(center,focus);
                zoom = -55*focus;
            }
        }
        if (boss!=null && !_metGuardian)
        {
            _metGuardian = true;
            _feedback.IntroduceGuardian();
        }
        if (_metGuardian && playing) _intro += dt;
        if (boss!=null && !_world.Events.Locked)
        {
            if (boss.IsWarden)
            {
                // Frame the full patrol above the flat arena floor. Basing
                // clearance on the last takeoff would move the camera every
                // time Ren caught the upper rail. The fixed lens needs more
                // headroom than the wider shot.
                var arena = _world.ActiveLevel.TileGenerator.ActiveTiles[^1];
                float headroom = steady ? 96 : boss.IsCrown ? 80 : 63;
                target.Y = Mathf.Max(target.Y,headroom-arena.Position.Y-arena.RightGroundY);
                if (!steady) zoom += 26;
            }
            if (!steady && _intro<1.32f)
            {
                float sight = 1-Mathf.SmoothStep(.48f,1.32f,_intro);
                float rider = _world.Player.Position.X;
                float margin = Mathf.Max(0,_camera.Size*GetViewport().GetVisibleRect().Size.Aspect()*.5f-73);
                float reveal = Mathf.Clamp((boss.Position.X-rider)*.5f,-margin,margin);
                target.X = Mathf.Lerp(target.X,rider+reveal,sight);
            }
        }
        _shuttle.Handoff(_rider.Position,_arrival,false,_preferences);
        if (!steady && _arrival<1.35f && !_metGuardian && !_world.Events.Locked)
        {
            float wide = 1-Mathf.SmoothStep(.12f,1.35f,_arrival);
            target.Y += 31*wide;
            zoom += 45*wide;
        }
    }
}

// The landing craft releases a supply case, then returns for the cargo.
// All positions are visual only. Ren is free to ride out of the column.
internal sealed class MissionTransfer(Node3D craft,Node3D freight,MeshInstance3D cone,MeshInstance3D[] rings,Vector3 origin)
{
    internal void Handoff(Vector3 rider,float seconds,bool outgoing,GameSettings settings)
    {
        float t = seconds/1.8f;
        bool visible = t<1 && !settings.ReducedMotion;
        if (craft.Visible!=visible)
        {
            craft.Visible = freight.Visible = cone.Visible = visible;
            foreach (var ring in rings) ring.Visible = visible;
        }
        if (!visible) return;
        Vector3 at = outgoing ? rider : origin;
        float approach = outgoing ? 1-Mathf.SmoothStep(0,.29f,t) : 0;
        float departure = Mathf.SmoothStep(outgoing ? .67f : .47f,1,t);
        float flight = departure-approach;
        var berth = at+new Vector3(0,112,-24);
        craft.Position = berth+new Vector3(555*flight,176*flight*flight,0);
        craft.Rotation = Vector3.Back*(.31f*flight);
        float hoist = outgoing ? Mathf.SmoothStep(.28f,.64f,t) : 1-Mathf.SmoothStep(0,.4f,t);
        float beam = (1-approach)*(1-Mathf.SmoothStep(outgoing ? .56f : .36f,outgoing ? .67f : .47f,t));
        cone.Position = at+new Vector3(0,53,-21);
        cone.Transparency = 1-beam*(settings.ReducedFlash ? .36f : .77f);
        freight.Position = at.Lerp(berth+Vector3.Down*19,hoist);
        freight.Scale = Vector3.One*Mathf.Max(.01f,Mathf.Sin(Mathf.Pi*hoist));
        freight.Rotation = Vector3.Up*(hoist*2.2f);
        for (int i=0;i<rings.Length;i++)
        {
            float u = Mathf.PosMod(t*(outgoing ? 2 : -2)+i/3f,1);
            var ring = rings[i];
            ring.Position = at+new Vector3(0,3+88*u,-21);
            ring.Scale = new(38-24*u,11,38-24*u);
            ring.Transparency = 1-Mathf.Sin(u*Mathf.Pi)*beam*(settings.ReducedFlash ? .32f : .86f);
        }
    }
}

public sealed partial class PlaceholderModels
{
    internal MissionTransfer BuildTransfer(Node3D view,Vector3 origin)
    {
        var craft = new Node3D { Scale = Vector3.One*1.9f };
        BuildShuttle(craft,Biome.Station,1,new("394767"),new("d55832"));
        craft.Name = "CourierShuttle";
        view.AddChild(craft);
        var cargo = new Node3D { Name = "FreightCase" };
        view.AddChild(cargo);
        using var crate = new ArmorDetails(paired:true);
        crate.Panel(new("d26a37"),7,7,ArmorDetails.Mark.Courier,default,new(8,6),
            new(-10,7),new(10,7),new(10,-7),new(-10,-7));
        for (int s=-1;s<=1;s+=2) crate.Bar(Ink,8,new(s*9,-8),new(s*9,8),2,8);
        Fit(cargo,crate.Bake(),false);
        var cone = LampBeam(view,default,Cyan);
        cone.Name = "TransferBeam";
        var rings = new MeshInstance3D[3];
        var shape = new TorusMesh { InnerRadius = .946f,OuterRadius = 1,Rings = 48,RingSegments = 6 };
        for (int i=0;i<rings.Length;i++)
        {
            rings[i] = new MeshInstance3D { Mesh = shape,MaterialOverride = _lighting.Lens(Cyan),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            view.AddChild(rings[i]);
        }
        return new(craft,cargo,cone,rings,origin);
    }
}
