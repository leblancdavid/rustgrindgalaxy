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
                // Swept trailing edge, overlapping spars and a painted tip.
                parts.Part(axis*7,new(3,14,4),dark,a);
                parts.Part(axis*18,new(7,20,3),accent,a+.08f,finish:FinishMap.Enamel);
                parts.Part(axis*19-cross*3,new(3,18,2),steel,a-.13f,finish:FinishMap.Panel);
                parts.Part(axis*31-cross*1.5f,new(4,12,3),edge,a+.11f);
                parts.Part(axis*35-cross*2,new(4.5f,4,4),dark,a+.11f);
                parts.Part(axis*11+Vector3.Back*2,new(7,3,2),body,a);
                parts.Part(axis*20+cross*2+Vector3.Back*1.6f,new(1,13,1),edge,a+.08f);
                for (int j=0;j<2;j++)
                    parts.Part(axis*(26+j*3)-cross+Vector3.Back*2,new(4,1.5f,1),body,a+.21f);
                lights.Lamp(axis*35-cross*2+Vector3.Back*2.5f,2.5f,1.5f,new("ffc18c"),a);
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
                parts.Part(axis*19,new(10,3,4),steel,a);
                parts.Part(axis*20,new(2,9,3),dark,a);
                parts.Part(axis*20+Vector3.Back*2,new(6,1,1),edge,a);
                lights.Lamp(axis*19+Vector3.Back*3,4,1,new("ffaf66"),a);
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
                parts.Part(new(s*11,-40,9),new(5,3,2),edge);
                parts.Part(new(s*11,-31,9),new(5,5,2),dark,.785f);
                lights.Lamp(new(s*10,-31,9),2,2,new("ffb26d"));
            }
            parts.Part(new(0,-21,0),new(7,5,5),accent);
            parts.Part(new(0,-21,3),new(4,4,2),dark,.785f);
            parts.Part(new(0,-21,4),new(2,2,2),edge,.785f);
            var freight = accent.Lerp(new Color("c26a34"),.46f);
            parts.Part(new(0,-35,0),new(24,12,15),freight,finish:FinishMap.Panel);
            if (rng.Next(2)==0)
            {
                for (int i=-1;i<=1;i++) parts.Part(new(6*i,-35,8),new(3,11,2),dark,-.3f);
            }
            else
            {
                for (int i=-3;i<=3;i++) parts.Part(new(3*i,-35,8),new(1.6f,10,2),steel,finish:FinishMap.Grate);
                parts.Part(new(0,-35,10),new(7,7,2),dark,.785f);
                parts.Part(new(0,-35,11),new(4,4,2),edge,.785f);
            }
            for (int s=-1;s<=1;s+=2) parts.Part(new(0,-35+s*5,9),new(21,1.4f,2),body);
        }
        var mount = parts.Attach(layer,_armor ??= ArmorMesh(),name);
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
            parts.Part(axis*31,new(18,6,7),body,a);
            parts.Part(axis*24,new(14,1.6f,3),accent,a);
            parts.Part(axis*27,new(2.4f,8,3),dark,a);
            if (i%3==0)
            {
                parts.Part(axis*16,new(3,29,4),dark,a);
                parts.Part(axis*15+Vector3.Back*2,new(1,17,1),edge,a);
                parts.Part(axis*31,new(11,10,9),dark,a);
                parts.Part(axis*31+Vector3.Back*5,new(8,3,2),edge,a);
                lights.Lamp(axis*31+Vector3.Back*6.5f,7,1.5f,new("b1b0ff"),a);
            }
            else
            {
                parts.Part(axis*31+Vector3.Back*4,new(12,1,2),accent,a);
                parts.Part(axis*34+Vector3.Back,new(8,2,5),dark,a);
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
        parts.Part(new(0,0,11),new(12,12,4),Ice,.785f);
        parts.Part(new(0,0,14),new(8,8,4),Ink,.785f);
        lights.Lamp(new(0,0,17),5,5,Cyan,.785f);
        for (int s=-1;s<=1;s+=2)
        {
            parts.Part(new(0,s*23,-8),new(5,47,4),Steel);
            parts.Part(new(0,s*40,-8),new(12,5,6),Ice);
            parts.Part(new(0,s*47,-8),new(2,10,3),Gold);
            lights.Lamp(new(0,s*52,-6),2,2,Cyan);
            parts.Part(new(s*36,0,-6),new(72,4,5),Steel);
            parts.Part(new(s*56,0,-5),new(27,34,2),Gold);
            for (int i=0;i<3;i++)
            for (int j=-1;j<=1;j++)
            {
                var cell = new Vector3(s*(48+i*8),j*10,-3);
                parts.Part(cell,new(7,9,3),new("416098"),finish:FinishMap.Panel);
                parts.Part(cell+Vector3.Back*1.5f,new(6,.75f,1),new("86b4e0"));
            }
            lights.Lamp(new(s*72,0,-3),2,3,Red);
        }
        parts.Attach(station,_armor ??= ArmorMesh());
        AttachLights(lights,station);
        return station;
    }

    // Beyond the crew deck windows. The tug crosses between the ship and the orbital yard.
    internal Node3D BuildShipyard(Node3D scene)
    {
        var stars = new Scenery();
        var random = new System.Random(31);
        for (int i=0;i<120;i++)
            stars.Part(new(random.Next(640),-random.Next(65,232),-345),new(1+(i%3)*.45f,1,1),Ice);
        stars.Attach(scene,_box,"Stars").MaterialOverride = Paint(new("e6edff"),true,FinishMap.Enamel);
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
