using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly record struct Machine(Node3D Mount, float X, float Speed, Form Kind, float Phase);
    private readonly List<Machine> _machines = new();
    private float _bladeAngle;

    // Moving parts share their frame's parallax parent and scale. Each assembly
    // uses one batch, with all its pieces authored relative to the bearing.
    private void Landmark(Node3D layer, Scenery frame, Form kind, Vector3 foot, float scale, Color body, Color accent)
    {
        if (kind is not (Form.Windmill or Form.Derrick or Form.Dock))
        {
            frame.Draw(kind,foot,scale,body,accent);
            return;
        }
        var parts = new Scenery();
        var lights = new Scenery();
        var dark = body.Darkened(.32f);
        var edge = accent.Lerp(Ice,.17f);
        if (layer==_ridge)
        {
            // Raise the bearing above adjacent trees and service tanks. Extend the
            // foundation into the original terrace without moving the terrain.
            float rise = kind==Form.Dock ? 25 : 44;
            frame.Part(foot+Vector3.Up*rise*.5f,new(11*scale,rise+5,13*scale),dark);
            for (int s=-1;s<=1;s+=2)
                frame.Part(foot+new Vector3(s*9,rise*.45f,0),new(4,rise,8),body,s*.34f);
            foot += Vector3.Up*rise;
            frame.Part(foot,new(29*scale,6,22*scale),dark);
            frame.Part(foot+Vector3.Up*3,new(24*scale,2,23*scale),accent);
        }
        frame.Draw(kind,foot,scale,body,accent);
        var rng = SiteRandom(foot,(int)kind);
        var steel = body.Lerp(new Color("8397a8"),.47f);
        Vector3 pivot;
        string name;
        if (kind == Form.Windmill)
        {
            name = "Turbine";
            pivot = new(0,66,13);
            int blades = rng.Next(4)==0 ? 4 : 3;
            for (int i=0;i<blades;i++)
            {
                float a = i*Mathf.Tau/blades;
                var axis = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
                var cross = new Vector3(axis.Y,-axis.X,0);
                // The cuff and tip wrap the spar. The two lamps turn with it.
                parts.Part(axis*7,new(3,14,4),dark,a);
                parts.Part(axis*18,new(7,20,3),accent,a+.08f,finish:FinishMap.Enamel);
                parts.Part(axis*30-cross*1.5f,new(5,13,3.4f),edge,a+.11f);
                parts.Part(axis*35-cross*2,new(4.5f,4,4),dark,a+.11f);
                parts.Part(axis*10,new(7.5f,4,4.5f),body,a);
                lights.SideLights(axis*35-cross*2,2.15f,2.5f,1.5f,new("ffc18c"),a+.11f);
            }
        }
        else if (kind == Form.Dock)
        {
            name = "DockRing";
            pivot = new(0,65,11);
            DockRing(parts,lights,body,accent);
            for (int j=0;j<4;j++)
            {
                float a = (j+.5f)*Mathf.Pi*.5f;
                var axis = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
                parts.Part(axis*19,new(10,3.5f,5),steel,a);
                parts.Part(axis*20,new(2,9,3),dark,a);
                lights.SideLights(axis*19,2.65f,4,1,new("ffaf66"),a);
            }
        }
        else
        {
            name = "Hoist";
            pivot = new(56,81,0);
            for (int s=-1;s<=1;s+=2)
            {
                parts.Part(new(s*2,-11,0),new(1.3f,23,2),dark);
                parts.Part(new(s*5,-25,0),new(1.5f,13,2),dark,s*.87f);
                parts.Part(new(s*11,-35,0),new(3,14,17),body);
                parts.Part(new(s*11,-40,0),new(5,3,19),edge);
                parts.Part(new(s*11,-31,0),new(5,5,19),dark,.785f);
                lights.SideLights(new(s*11,-31,0),9.7f,2,2,new("ffb26d"));
            }
            parts.Part(new(0,-21,0),new(7,5,5),accent);
            parts.Part(new(0,-21,0),new(4,4,7),dark,.785f);
            parts.Part(new(0,-21,0),new(2,2,8),edge,.785f);
            var freight = accent.Lerp(new Color("c26a34"),.46f);
            parts.Part(new(0,-35,0),new(24,12,15),freight,finish:rng.Next(2)==0 ? FinishMap.Bulkhead : FinishMap.Radiator);
            parts.Part(new(0,-35,0),new(6,6,17),dark,.785f);
            parts.Part(new(0,-35,0),new(3.5f,3.5f,18),edge,.785f);
            for (int s=-1;s<=1;s+=2) parts.Part(new(0,-35+s*5,0),new(21,1.8f,17),body);
        }
        var mount = parts.Attach(layer,Casting,name);
        if (layer!=_foreground) AttachLights(lights,mount);
        mount.SetMeta("mechanism",name);
        mount.Position = foot+pivot*scale;
        mount.Scale = Vector3.One*scale;
        float phase = Mathf.PosMod(foot.X*.019f+foot.Y*.013f,Mathf.Tau);
        float speed = layer==_ridge ? RidgeSpeed : layer==_foreground ? FringeSpeed : 1;
        _machines.Add(new(mount,mount.Position.X,speed,kind,phase));
        mount.Rotation = Vector3.Back*Angle(kind,phase);
    }

    private static void DockRing(Scenery parts,Scenery lights,Color body,Color accent)
    {
        var dark = body.Darkened(.32f);
        var edge = accent.Lerp(Ice,.17f);
        for (int i=0;i<12;i++)
        {
            float a = i*Mathf.Tau/12;
            var axis = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
            parts.Part(axis*31,new(18,6,7),body,a,finish:FinishMap.Bulkhead);
            parts.Part(axis*24,new(14,1.6f,3),accent,a);
            parts.Part(axis*27,new(2.4f,8,3),dark,a);
            if (i%3==0)
            {
                parts.Part(axis*16,new(3,29,4),dark,a);
                parts.Part(axis*31,new(11,10,9),dark,a);
                parts.Part(axis*31,new(8,3,11),edge,a);
                lights.SideLights(axis*31,5.7f,7,1.5f,new("b1b0ff"),a);
            }
            else
            {
                parts.Part(axis*34,new(8,2,6),dark,a,finish:FinishMap.Grate);
            }
        }
    }

    // The orbital view shows the same docking ring, with its hub and solar arrays in frame.
    internal Node3D OrbitalStation()
    {
        var station = new Node3D { Name = "OrbitalStation", RotationDegrees = new(-8,22,-11) };
        var parts = new Scenery();
        var lights = new Scenery();
        DockRing(parts,lights,Ice,Gold);
        parts.Part(Vector3.Zero,new(18,18,21),Steel,.785f);
        parts.Part(Vector3.Zero,new(12,12,25),Ice,.785f);
        parts.Part(Vector3.Zero,new(8,8,29),Ink,.785f);
        lights.SideLights(Vector3.Zero,14.7f,5,5,Cyan,.785f);
        for (int s=-1;s<=1;s+=2)
        {
            parts.Part(new(0,s*23,-8),new(5,47,4),Steel);
            parts.Part(new(0,s*40,-8),new(12,5,6),Ice);
            parts.Part(new(0,s*47,-8),new(2,10,3),Gold);
            lights.SideLights(new(0,s*51,-8),1.7f,2,2,Cyan);
            parts.Part(new(s*36,0,-6),new(72,4,5),Steel);
            parts.Part(new(s*56,0,-5),new(27,34,2),Gold);
            for (int i=0;i<3;i++)
            for (int j=-1;j<=1;j++)
            {
                var cell = new Vector3(s*(48+i*8),j*10,-5);
                parts.Part(cell,new(7,9,4),new("416098"),finish:FinishMap.Solar);
            }
            parts.Part(new(s*71,0,-6),new(4,7,6),Ink);
            lights.SideLights(new(s*71,0,-6),3.2f,2,3,Red);
        }
        parts.Attach(station,Casting);
        AttachLights(lights,station);
        return station;
    }

    // Beyond the crew deck windows. The tug crosses between the ship and the orbital yard.
    internal Node3D BuildShipyard(Node3D scene)
    {
        var stars = new Scenery();
        var random = new System.Random(31);
        for (int i=0;i<120;i++)
        {
            float size = .34f+(i%3)*.38f;
            stars.Lamp(new(random.Next(640),-random.Next(65,232),-345),size,size,
                i%5==0 ? new("ffd399") : new("c8ddff"));
        }
        stars.Attach(scene,_halo,"Stars").MaterialOverride = _vistaLights;
        var yard = OrbitalStation();
        yard.Position = new(194,-132,-262);
        yard.Scale = Vector3.One*.78f;
        scene.AddChild(yard);
        var tug = new Node3D();
        BuildShuttle(tug,Biome.Industrial,1,new("253751"),new("de8243"));
        tug.Scale = Vector3.One*.7f;
        scene.AddChild(tug);
        return tug;
    }

    private float Angle(Form kind,float phase) => kind switch
    {
        Form.Windmill => phase-_bladeAngle,
        Form.Dock => phase+_motionTime*.19f,
        _ => .087f*Mathf.Sin(phase+_motionTime*1.14f)
    };

    private void MoveLandmarks(Vector3 focus,float dt,float wind)
    {
        if (_weather.ReducedMotion)
        {
            _foliage.SetShaderParameter("breeze",Vector2.Zero);
            return;
        }
        _foliage.SetShaderParameter("breeze",new Vector2(_motionTime,Mathf.Clamp(wind/65,.14f,1)));
        _bladeAngle += dt*(.42f+Mathf.Min(1.4f,Mathf.Abs(wind)*.015f));
        foreach (var machine in _machines)
        {
            if (Mathf.Abs(machine.X-focus.X*machine.Speed)>850) continue;
            machine.Mount.Rotation = Vector3.Back*Angle(machine.Kind,machine.Phase);
        }
    }
}
