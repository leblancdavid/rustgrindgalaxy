using Godot;

// Switch the signal on the gameplay tick. Only the mechanical parts take
// time to travel, including when a suppression ends mid-stroke.
internal partial class RouteSignal : Node3D
{
    internal readonly Node3D On = new() { Name = "On", Visible = false };
    internal readonly Node3D Off = new() { Name = "Off" };
    internal System.Action<float> Deploy;
    internal MeshInstance3D Beam;
    private float _travel = -1, _age;
    internal RouteSignal()
    {
        AddChild(On);
        AddChild(Off);
    }

    internal void ShowState(bool enabled, float dt, bool steady)
    {
        float end = enabled ? 1 : 0;
        if (_travel==end && On.Visible==enabled) return;
        On.Visible = enabled;
        Off.Visible = !enabled;
        _travel = steady || _travel<0 ? end : Mathf.MoveToward(_travel,end,dt/.3f);
        Deploy(_travel);
    }

    internal void ShowBeacon(bool active, float dt, GameSettings settings)
    {
        ShowState(active,dt,settings.ReducedMotion);
        if (!active) { _age = 0; return; }
        // Do not replay part of the launch if motion is re-enabled mid-shot.
        _age = settings.ReducedMotion ? 1f : _age+dt;
        Beam.SetInstanceShaderParameter("age",_age);
        Beam.SetInstanceShaderParameter("steady",settings.ReducedMotion);
        Beam.SetInstanceShaderParameter("dim",settings.ReducedFlash);
    }
}

public sealed partial class PlaceholderModels
{
    private static void SignalLight(Node3D root,Vector3 at,Color tint,float reach)
        => root.AddChild(new OmniLight3D { Name = "SignalLight", Position = at, LightColor = tint,
            OmniRange = reach, OmniAttenuation = .27f, LightEnergy = 3.8f, LightSpecular = .38f });

    private void Strip(Node3D parent, Vector3 p, Vector3 size, Color color, float angle = 0)
    {
        var lamp = Box(parent,p,size,color,angle);
        lamp.MaterialOverride = _lighting.Lens(color);
        lamp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    internal RouteSignal Gate()
    {
        var gate = new RouteSignal { Name = "ExtractionGate" };
        Hull(gate,new(0,29,-6),new(54,10,15),Ink);
        Hull(gate,new(0,34,-6),new(37,4,11),Steel);
        using var frame = new ArmorDetails();
        var locks = new Node3D[6];
        // Each pair slides behind its own guide. The tips and faceplates
        // share a mesh so they stay together all the way into the columns.
        using var latch = new ArmorDetails();
        latch.Plate(ArmorDetails.Iron,-2,4,new(0,1),new(9,3),new(13,3),new(13,-3),new(2,-3),new(0,-1));
        latch.Bar(ArmorDetails.Alloy,-1.6f,new(2,1),new(12,2.5f),.8f);
        latch.Bar(Ink,-1.45f,new(3,-.8f),new(13,.55f),2.3f);
        latch.Bar(ArmorDetails.Brass,-1.1f,new(4,-.74f),new(12,.26f),.7f);
        latch.Bar(Gold,-1,new(1,-1.6f),new(2,.9f),1.8f);
        latch.Disc(ArmorDetails.Alloy,-.92f,new(9,0),.62f);
        var tongue = latch.Bake();
        for (int s=-1;s<=1;s+=2)
        {
            int x = 21*s;
            Hull(gate,new(x,6,-7),new(10,47,13),Steel);
            Hull(gate,new(x,-9,-5),new(15,16,19),Ink);
            Hull(gate,new(x,23,-5),new(14,15,16),Ink);
            frame.Bar(ArmorDetails.Alloy,2,new(x,0),new(x,18),5);
            frame.Hinge(new(x,24),4,4);
            frame.Bar(ArmorDetails.Iron,4,new(x,1),new(x,17),3.5f);
            frame.Bar(ArmorDetails.Carbon,2,new(x+s*4,1),new(x+s*4,18),2);
            frame.Bar(ArmorDetails.Brass,3,new(x+s*4,5),new(x+s*4,15),1);
            frame.Bar(ArmorDetails.Alloy,4,new(x-5,-16),new(x+5,-16),1.6f);
            for (int j=0;j<4;j++)
                frame.Bar(ArmorDetails.Iron,3,new(s*(7+j*4),31),new(s*(8+j*4),34),2);
            for (int i=0;i<3;i++) frame.Bar(Gold,5,new(x-4,-14+i*4),new(x+4,-11+i*4),2);
            Strip(gate.On,new(x,8,3),new(2.5f,17,2),Green);
            Strip(gate.Off,new(x,8,3),new(2.5f,7,2),Gold);
            Strip(gate.Off,new(0,28,3),new(12,2,2),Gold,s*.68f);
            for (int i=-1;i<=1;i++)
                Strip(gate.On,new(i*9,28+s*2,3),new(6,2,2),Green,-s*.72f);
            for (int i=0;i<3;i++)
            {
                float y = -7+8*i;
                frame.Bar(Ink,1,new(s*12,y),new(s*19,y),7,9);
                frame.Bar(ArmorDetails.Alloy,1.4f,new(s*12,y-2.8f),new(s*12,y+2.8f),1.3f,5);
                frame.Disc(ArmorDetails.Brass,2,new(s*16,y),.85f);
                var bolt = new MeshInstance3D { Mesh=tongue, MaterialOverride=_hardware,
                    Name=(s<0 ? "LeftLock" : "RightLock")+i, Scale=new(s,1,1) };
                gate.AddChild(bolt);
                locks[2*i+(s+1)/2] = bolt;
            }
        }
        gate.Deploy = t =>
        {
            for (int i=0;i<3;i++)
            {
                float delay = .105f*(2-i);
                float x = 12.5f*Mathf.SmoothStep(delay,.79f+delay,t);
                locks[2*i].Position = new(-x,-7+8*i,0);
                locks[2*i+1].Position = new(x,-7+8*i,0);
            }
        };
        Fit(gate,frame.Bake());
        Halo(gate.On,Green,88,82,13);
        SignalLight(gate.On,new(0,12,24),Green,87);
        return gate;
    }

    private ShaderMaterial _beaconBeam;

    private RouteSignal Checkpoint()
    {
        var post = new RouteSignal { Name = "Checkpoint" };
        Hull(post,new(0,5,0),new(22,10,16),Ink);
        Hull(post,new(0,13,0),new(13,16,10),Steel);
        Hull(post,new(0,21,0),new(18,6,15),Ink);
        using var frame = new ArmorDetails();
        frame.Bar(ArmorDetails.Iron,8.4f,new(-8,5),new(8,5),4,2);
        for (int i=-2;i<=2;i++) frame.Bar(Ink,9,new(i*2-1,4),new(i*2,6),1);
        // Recess the check mark and unfold the two reflectors around the lens.
        frame.Bar(Ink,5.7f,new(-6,14),new(6,14),9,3);
        using var cap = new ArmorDetails();
        cap.Bar(Steel,2,new(0,0),new(0,7),3,5);
        cap.Bar(ArmorDetails.Brass,2.5f,new(0,1),new(0,6),1.3f);
        cap.Hinge(default,3,1.9f);
        var reflector = cap.Bake();
        var fins = new Node3D[2];
        for (int s=-1;s<=1;s+=2)
        {
            Hull(post,new(s*8,10,0),new(3,13,7),Steel,s*.18f);
            frame.Hinge(new(s*8,5),8.5f,1.9f);
            frame.Bar(ArmorDetails.Brass,5,new(s*8,9),new(s*7,17),1);
            frame.Bar(ArmorDetails.Alloy,8,new(s*7,19),new(s*7,23),2,2);
            Strip(post.Off,new(s*3,14,6),new(7,2,1),Cyan,-s*.68f);
            frame.Bar(Ink,8,new(s*9,19),new(s*9,23),4,6);
            frame.Bar(ArmorDetails.Alloy,8.4f,new(s*9,18.5f),new(s*9,23),1.2f);
            var fin = new MeshInstance3D { Name=s<0 ? "PortFin" : "StarboardFin",
                Mesh=reflector, MaterialOverride=_hardware, Position=new(s*9,22,6) };
            post.AddChild(fin);
            fins[(s+1)/2] = fin;
        }
        post.Deploy = t =>
        {
            float tilt = Mathf.Lerp(2.98f,.79f,Mathf.SmoothStep(0,.8f,t));
            fins[0].Rotation = Vector3.Back*tilt;
            fins[1].Rotation = -fins[0].Rotation;
        };
        Fit(post,frame.Bake());
        Strip(post,new(0,23,5),new(14,2,4),Cyan);
        Strip(post.On,new(0,24,0),new(7,2,7),Ice);
        // Anchor the bottom to the lens. The camera's up axis projects
        // straight up and recedes behind Ren, even on the steepest descent.
        _beaconBeam ??= new ShaderMaterial { Shader=GD.Load<Shader>("res://scripts/world/BeaconBeam.gdshader") };
        post.On.AddChild(post.Beam = new MeshInstance3D {
            Name="Beam", Position=new(0,24,0), Basis=MissionView3D.RideBasis,
            Mesh=new QuadMesh { Size=new(32,1600), CenterOffset=Vector3.Up*800 },
            MaterialOverride=_beaconBeam, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        Strip(post.On,new(-3,13,6),new(5,2,2),Ice,-.76f);
        Strip(post.On,new(2,14,6),new(10,2,2),Ice,.84f);
        Halo(post,Cyan,48,40,21);
        Halo(post.On,Cyan,47,46,25);
        SignalLight(post.On,new(0,27,16),Cyan,82);
        return post;
    }

    private RouteSignal ShockTrap()
    {
        var trap = new RouteSignal { Name = "ShockTrap" };
        Hull(trap,new(0,-4,0),new(25,8,14),Ink);
        using var baseplate = new ArmorDetails();
        using var sleeves = new ArmorDetails();
        var rack = new Node3D { Name="Insulators" };
        trap.AddChild(rack);
        var tips = new Node3D { Name="Contacts" };
        trap.On.AddChild(tips);
        for (int i=-1;i<=1;i++)
        {
            Hull(trap,new(i*8,-1,0),new(7,4,12),Steel);
            float x = i*8;
            baseplate.Bar(Ink,7,new(x-3,-1),new(x+3,-1),2.6f,10);
            baseplate.Bar(ArmorDetails.Alloy,7.3f,new(x-2.5f,0),new(x+2.5f,0),.8f);
            sleeves.Bar(Ink,4.7f,new(x,0),new(x-1,5),5.5f,9);
            for (int j=0;j<2;j++)
                sleeves.Bar(j==0 ? ArmorDetails.Alloy : ArmorDetails.Brass,5,
                    new(x-2.7f-j*.46f,1.1f+j*1.9f),new(x+2.2f-j*.46f,2.2f+j*1.9f),.84f,10);
            Hull(tips,new(x-1.1f,5,0),new(4.4f,7,8),Red,.23f);
            Strip(tips,new(x-1.75f,8,1),new(3,2.6f,7),new("ffae86"),.23f);
            Strip(trap.On,new(i*8,-4,8),new(5,2,1),Red);
        }
        for (int s=-1;s<=1;s+=2)
        {
            baseplate.Bar(ArmorDetails.Iron,8,new(s*11.6f,-7),new(s*11.6f,-1),2.6f,15);
            baseplate.Disc(ArmorDetails.Alloy,8.5f,new(s*11.6f,-5),.8f);
        }
        Fit(trap,baseplate.Bake());
        Fit(rack,sleeves.Bake());
        trap.Deploy = t =>
        {
            // The base lamps and exposed red ends warn immediately. Extend
            // the contacts ahead of their sleeves as the trap rearms.
            tips.Position = Vector3.Down*(5.3f*(1-Mathf.SmoothStep(0,.62f,t)));
            rack.Position = Vector3.Down*(5.3f*(1-Mathf.SmoothStep(.2f,1,t)));
        };
        Strip(trap.Off,new(0,-4,8),new(15,1.5f,1),Cyan);
        Halo(trap.On,Red,50,34,2);
        SignalLight(trap.On,new(0,9,14),Red,53);
        return trap;
    }

    private void BuildPad(Node3D root, Node2D source)
    {
        var (w,h) = source switch
        {
            BoostPad p => (p.PadWidth,p.PadHeight),
            LaunchPad p => (p.PadWidth,p.PadHeight),
            GrindBoost p => (p.PadWidth,p.PadHeight),
            _ => throw new System.ArgumentException(nameof(source))
        };
        bool up = source is LaunchPad;
        var signal = up ? Gold : Green;
        Hull(root,default,new(w,h,22),Ink);
        Halo(root,signal,w*1.43f,27,4);
        SignalLight(root,new(0,h*.5f+5,15),signal,58);
        var frame = new Scenery();
        for (int i=-1;i<=1;i++)
        {
            float x = i*w*.26f;
            Hull(root,new(x,h*.4f,0),new(w*.21f,4,21),Steel);
            // The top faces read differently even with the pad lights dimmed.
            float top = h*.4f+2;
            if (up)
            {
                frame.Part(new(x,top,0),new(w*.14f,.6f,15),Ink,finish:FinishMap.Carbon);
                for (int j=-1;j<=1;j++)
                    frame.Part(new(x,top+.3f,j*4),new(w*.12f,.7f,2),ArmorDetails.Brass,finish:FinishMap.Copper);
            }
            else if (source is GrindBoost)
            {
                frame.Part(new(x,top,0),new(w*.19f,.6f,9),Ink,finish:FinishMap.Carbon);
                frame.Part(new(x,top+.4f,0),new(w*.17f,.7f,4),ArmorDetails.Alloy);
            }
            else
                for (int j=-1;j<=1;j++)
                    frame.Part(new(x+j*w*.052f,top,0),new(1.5f,.6f,14),Ink,finish:FinishMap.Carbon);
            frame.Part(new(x,h*.4f,10.6f),new(w*.18f,2,1.5f),ArmorDetails.Alloy);
            frame.Part(new(x,h*.4f,11.4f),new(w*.12f,1,1),Ink);
            frame.Part(new(x,-h*.45f,10),new(w*.18f,1,2),Steel);
            for (int side=-1;side<=1;side+=2)
            {
                var point = up ? new Vector3(x+side*2,0,12) : new Vector3(x,side*2,12);
                Strip(root,point,new(6,2,2),signal,-side*.76f);
                if (up)
                {
                    frame.Part(new(x+side*2,-h*.31f,11),new(1.3f,2.8f,1.5f),ArmorDetails.Brass);
                    frame.Part(new(x+side*2,-h*.44f,11.5f),new(2.4f,1.1f,1.5f),ArmorDetails.Alloy);
                }
                else if (source is GrindBoost)
                    Strip(root,new(x,h*.5f,side*8),new(w*.18f,2,2),Green);
                else frame.Part(new(x-2.7f,side*1.45f,11.1f),new(1.2f,.74f,1),ArmorDetails.Alloy);
            }
        }
        for (int s=-1;s<=1;s+=2)
        {
            float x = s*(w*.5f-3);
            var collar = up ? ArmorDetails.Brass : source is GrindBoost ? ArmorDetails.Alloy : Steel;
            Hull(root,new(x,0,0),new(5,h+2,24),Steel);
            frame.Part(new(x,h*.5f,0),new(3,2.4f,19),collar);
            for (int j=-1;j<=1;j++)
                frame.Part(new(x,h*.5f+1.23f,j*4),new(2.1f,.47f,1.2f),Ink);
            frame.Part(new(x,0,12),new(3.4f,h*.8f,1),Ink);
            for (int end=-1;end<=1;end+=2)
                frame.Part(new(x,end*h*.46f,12),new(1.5f,1.5f,2),ArmorDetails.Alloy,.785f);
            Strip(root,new(x,0,13),new(2,h*.6f,1),signal);
        }
        frame.Attach(root,_armor,"PadHardware",castShadow:true);
    }
}
