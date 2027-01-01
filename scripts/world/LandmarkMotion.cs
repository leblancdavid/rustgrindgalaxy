using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly record struct Machine(Node3D Mount, float X, Form Kind, float Phase);
    private readonly List<Machine> _machines = new();
    private float _bladeAngle;

    private static void LostFreight(Scenery frame,Vector3 foot,Biome zone,int stage,float slope)
    {
        bool frozen = zone==Biome.Mountain;
        bool overgrown = zone is Biome.Hills or Biome.Jungle or Biome.Underwater;
        var red = new Color("ac4733");
        var ivory = new Color("cdbd9c");
        var hull = new Color("506078");
        var mount = new Basis(Vector3.Back,slope);
        void Part(float x,float y,float z,float w,float h,float d,Color tint,float roll=0,
            FinishMap finish=FinishMap.Enamel) =>
            frame.Part(foot+mount*new Vector3(x,y,z),new(w,h,d),tint,slope+roll,finish:finish);

        // Tail up, cockpit buried. The split wing and shipping crate repeat
        // the courier's ivory stripes and winged parcel insignia.
        float pitch = -.26f-stage*.12f;
        void Wreck(float x,float y,float z,float w,float h,float depth,Color c,float angle=0,FinishMap map=FinishMap.Enamel)
        {
            var at = new Vector2(x,y).Rotated(pitch);
            Part(at.X-21,at.Y+50-stage*11,z,w,h,depth,c,angle+pitch,map);
        }
        Wreck(-2,-2,0,103,31,27,hull,0,FinishMap.Cladding);
        Wreck(-28,16,0,64,9,30,red,0,FinishMap.Cladding);
        Wreck(-47,32,0,16,42,14,red,.49f,FinishMap.Cladding);
        Wreck(-55,43,0,17,4,15,ivory,.49f);
        Wreck(-38,29,0,5,26,9,hull,.69f,FinishMap.Alloy);
        Wreck(-57,0,0,22,24,24,Ink,0,FinishMap.HeatShield);
        Wreck(-68,0,0,3,27,26,hull);
        for (int j=0;j<3;j++)
            Wreck(-61+4*j,0,0,2,25,26,j==1 ? ArmorDetails.Brass : hull);
        Wreck(-41,1,13,23,17,6,Ink,0,FinishMap.Radiator);
        Wreck(-39,11,13,26,2,7,ivory);
        Wreck(30,12,0,41,18,25,Ink,-.34f);
        Wreck(30,15,13,32,8,3,new("326080"),-.34f);
        Wreck(28,21,0,36,3,29,ivory,-.34f);
        for (int j=-1;j<=1;j++) Wreck(29+j*9,15-j*3,15,2,11,3,Ink,.24f);
        Wreck(43,0,0,38,14,29,red,-.26f,FinishMap.Cladding);
        Wreck(46,-6,0,27,5,31,ivory,.4f);
        Wreck(-4,1,16,46,24,6,red,0,FinishMap.Cladding);
        Wreck(-4,1,20,11,11,2,ivory,.785f);
        for (int s=-1;s<=1;s+=2)
        {
            Wreck(-4+s*13,4,20,12,4,2,ivory,s*.13f);
            Wreck(-4+s*11,-2,20,7,2,2,ivory);
        }
        Part(51,26,7,74,13,15,hull,.43f,FinishMap.Cladding);
        Part(51,27,15,69,3,2,Ink,.43f);
        Part(78,39,8,17,14,16,red,.43f);
        Part(72,29,26,31,33,24,ivory,-.2f,FinishMap.Bulkhead);
        Part(72,29,39,28,7,2,red,-.2f);
        for (int s=-1;s<=1;s+=2)
            Part(72+s*9,29-s*1.8f,39,3,33,3,hull,-.2f,FinishMap.Braid);
        if (stage==0)
        {
            // A bent distress mast still carries a faded pennant.
            Part(89,48,0,3,102,3,ArmorDetails.Alloy,-.14f);
            Part(81,91,0,29,13,3,red,.14f,FinishMap.Canvas);
            Part(74,90,2,4,12,2,ivory,.14f);
        }
        if (frozen) Wreck(-15,22,0,65,6,32,new("c8e7ff"),0,FinishMap.Ice);
        if (overgrown)
            for (int i=0;i<5;i++)
                Wreck(-39+11*i,6,22,4,34+i%3*9,4,new("4c7749"),.16f*i,FinishMap.Moss);
        for (int j=0;j<6;j++)
            Part(-80+31*j,4,30,38,39+stage*10,26,hull.Darkened(.4f),j*.63f,
                frozen ? FinishMap.Ice : overgrown ? FinishMap.Moss : FinishMap.Basalt);
    }

    // Moving parts share their frame's parallax parent and scale. Each assembly
    // uses one batch, with all its pieces authored relative to the bearing.
    private void Landmark(Node3D section, Scenery frame, Form kind, Vector3 foot, float scale, Color body, Color accent,
        float slope = 0)
    {
        if (kind is not (Form.Windmill or Form.Derrick or Form.Dock))
        {
            frame.Draw(kind,foot,scale,body,accent,slope);
            return;
        }
        var parts = new Scenery();
        var lights = new Scenery();
        var dark = body.Darkened(.32f);
        var edge = accent.Lerp(Ice,.17f);
        var layer = section.GetParent();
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
        frame.Draw(kind,foot,scale,body,accent,slope);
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
        var mount = parts.Attach(section,Casting,name);
        if (layer!=_foreground) AttachLights(lights,mount);
        mount.SetMeta("mechanism",name);
        // Move the bearing with the tilted frame. Hanging loads still swing
        // around the vertical and rotors keep their own angular motion.
        mount.Position = foot+pivot.Rotated(Vector3.Back,slope)*scale;
        mount.Scale = Vector3.One*scale;
        float phase = Mathf.PosMod(foot.X*.019f+foot.Y*.013f,Mathf.Tau);
        if (mount.IsInsideTree()) _machines.Add(new(mount,mount.GlobalPosition.X,kind,phase));
        mount.Rotation = Vector3.Back*Angle(kind,phase);
    }

    private static void DockRing(Scenery parts,Scenery lights,Color body,Color accent)
    {
        var dark = body.Lerp(Ink,.68f);
        var edge = accent.Lerp(Ice,.17f);
        for (int i=0;i<12;i++)
        {
            float a = i*Mathf.Tau/12;
            var axis = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
            parts.Part(axis*31,new(17,6,7),dark,a,finish:FinishMap.Cladding);
            parts.Part(axis*24,new(13.4f,1.2f,3),accent,a);
            parts.Part(axis*27,new(2.4f,8,3),dark,a);
            for (int s=-1;s<=1;s+=2)
            {
                float b = a+s*Mathf.Pi/24;
                var radial = new Vector3(-Mathf.Sin(b),Mathf.Cos(b),0);
                parts.Part(radial*31,new(7.51f,6.73f,8),body,b,finish:FinishMap.Bulkhead);
                parts.Part(radial*33,new(7.15f,.89f,8.54f),dark,b);
                parts.Part(radial*27,new(1.05f,6.3f,4),dark,b+s*.42f);
                if (i%3!=0) lights.SideLights(radial*31,4.15f,3.74f,.74f,Ice,b);
            }
            if (i%3==0)
            {
                parts.Part(axis*16,new(2.6f,29,4),dark,a);
                parts.Part(axis*17,new(.78f,19,4.6f),accent,a);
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
        var station = new Node3D { Name = "OrbitalStation", RotationDegrees = new(11,24,-12) };
        var parts = new Scenery();
        var lights = new Scenery();
        DockRing(parts,lights,new("b5c4ce"),new("cd8139"));
        parts.Wheel(default,18,17,Steel);
        parts.Wheel(default,15,21,Ink);
        parts.Wheel(default,12.7f,23,ArmorDetails.Alloy);
        parts.Wheel(default,10,24,Ink);
        parts.Wheel(default,6,25,Steel);
        for (int j=0;j<8;j++)
        {
            float a = j*Mathf.Tau/8;
            var axis = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
            parts.Part(axis*7.6f,new(3,2.3f,20),j%2==0 ? Steel : Gold,a);
            lights.SideLights(axis*5.5f,11.72f,1.65f,.84f,Cyan,a);
        }
        for (int s=-1;s<=1;s+=2)
        {
            parts.Part(new(0,s*23,-8),new(5,47,4),Steel);
            parts.Part(new(0,s*39,-8),new(11,4,6),Steel,finish:FinishMap.Radiator);
            parts.Part(new(0,s*43,-8),new(1.5f,7,3),Gold);
            parts.Part(new(0,s*44,-8),new(7,.85f,2),ArmorDetails.Alloy);
            lights.SideLights(new(0,s*46,-8),1.7f,1.5f,1.5f,Cyan);
            parts.Part(new(s*36,0,-6),new(72,4,5),Steel);
            parts.Part(new(s*40,0,-6),new(6,9,9),Steel,finish:FinishMap.Radiator);
            parts.Part(new(s*60,0,-5),new(33,1.5f,6),Gold);
            for (int i=0;i<4;i++)
            for (int j=-1;j<=1;j++)
            {
                var cell = new Vector3(s*(48+i*8),j*12,-5);
                parts.Part(cell,new(7.8f,11.8f,1.14f),Steel);
                parts.Part(cell,new(7.24f,11.2f,1.53f),new("324977"),finish:FinishMap.Solar);
            }
            parts.Part(new(s*77,0,-6),new(3,5,6),Ink);
            lights.SideLights(new(s*77,0,-6),3.2f,2,2,Red);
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
            if (Mathf.Abs(machine.X-focus.X)>1100) continue;
            machine.Mount.Rotation = Vector3.Back*Angle(machine.Kind,machine.Phase);
        }
    }
}
