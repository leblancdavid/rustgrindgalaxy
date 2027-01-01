using Godot;

// Switch the signal on the gameplay tick. Only the mechanical parts take
// time to travel, including when a suppression ends mid-stroke.
internal partial class RouteSignal : Node3D
{
    internal readonly Node3D On = new() { Name = "On", Visible = false };
    internal readonly Node3D Off = new() { Name = "Off" };
    internal System.Action<float> Deploy;
    internal System.Action DimHeader;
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

    internal void ShowGate(bool open,bool crossed,float dt,GameSettings settings)
    {
        ShowState(open,dt,settings.ReducedMotion);
        if (!crossed || DimHeader==null) return;
        DimHeader();
        DimHeader = null;
    }
}

public sealed partial class PlaceholderModels
{
    private static void SignalLight(Node3D root,Vector3 at,Color tint,float reach)
        => root.AddChild(new OmniLight3D { Name = "SignalLight", Position = at, LightColor = tint,
            OmniRange = reach, OmniAttenuation = .27f, LightEnergy = 3.8f, LightSpecular = .38f });

    internal MeshInstance3D Strip(Node3D parent, Vector3 p, Vector3 size, Color color, float angle = 0)
    {
        var lamp = Box(parent,p,size,color,angle);
        lamp.MaterialOverride = _lighting.Lens(color);
        lamp.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return lamp;
    }

    private enum SignalMark { Forward = 1, Launch, Locked, Up, Check, Caution }

    private static void PaintSignal(MeshInstance3D part,Color color,SignalMark mark)
    {
        var lens = color.SrgbToLinear();
        part.SetInstanceShaderParameter("signal_mark",new Vector4(lens.R,lens.G,lens.B,(float)mark));
    }

    private void Sign(Node3D parent,Vector3 center,Vector3 size,Color color,SignalMark mark)
        => PaintSignal(Cowl(parent,center,size,Ink),color,mark);

    internal RouteSignal Gate(bool race,bool orbital)
    {
        var gate = new RouteSignal { Name = "ExtractionGate" };
        // Seat the shoes on the far lip so the whole header stays behind the
        // tilted beam. The signal light and the crossing plane stay in place.
        float track = orbital ? -30 : -6;
        var arch = new Node3D { Name = "Arch", Position = new(0,0,track) };
        gate.AddChild(arch);
        gate.On.Position = gate.Off.Position = arch.Position;
        Cowl(arch,new(0,29,0),new(54,13,16),Ink,finish:FinishMap.Bulkhead,profile:Casting);
        Cowl(arch,new(0,46,0),new(57,23,18),Steel,finish:FinishMap.Panel,profile:Casting)
            .PrintPanel(top:PanelPrint.Vent);
        var header = new Vector3(0,46,0);
        var size = new Vector3(51,18,21);
        var ready = Cowl(gate.On,header,size,Ink,profile:Casting);
        ready.Name = "Arrows";
        PaintSignal(ready,Green,SignalMark.Forward);
        // Leave the lower guides on under the orbital beam.
        gate.DimHeader = () => PaintSignal(ready,Green.Darkened(.82f),SignalMark.Forward);
        PaintSignal(Cowl(gate.Off,header,size,Ink,profile:Casting),Gold,SignalMark.Locked);
        if (race) RaceFinish(gate);
        using var frame = new ArmorDetails(paired:true);
        frame.Grille(ArmorDetails.Iron,9,4,new(0,29),28,9);
        var locks = new Node3D[6];
        // Each pair slides behind its own guide. The tips and faceplates
        // share a mesh so they stay together all the way into the columns.
        using var latch = new ArmorDetails(paired:true);
        latch.Plate(ArmorDetails.Iron,4,4,new(0,1),new(9,3),new(13,3),new(13,-3),new(2,-3),new(0,-1));
        latch.Bar(Gold,4.5f,new(1,-1.6f),new(2,.9f),1.8f,3);
        latch.Disc(ArmorDetails.Alloy,4.3f,new(9,0),1.2f,1,ArmorDetails.Mark.Bolt);
        latch.Bar(Ink,4.16f,new(3.3f,-1.1f),new(6.7f,-1.1f),.68f,.5f);
        var tongue = latch.Bake();
        for (int s=-1;s<=1;s+=2)
        {
            int x = 21*s;
            // The outer ribs carry the raised display. Keep the inner guides
            // and their full retraction stroke on the original track.
            frame.Bar(Ink,8,new(s*35,-10),new(s*35,21),13,9);
            frame.Bar(Steel,8.5f,new(s*35,18),new(s*32,36),12,10);
            frame.Bar(Steel,8,new(s*32,33),new(s*19,49),15,9);
            // Recess the foot light into a chamfered shoe. The bolts sit
            // above the lens, clear of the moving locks on the inner track.
            frame.Plate(Steel,10,11,new(s*25,-16),new(s*25,-4),new(s*40,-4),
                new(s*43,-6.8f),new(s*43,-14.2f),new(s*41.2f,-16));
            frame.Bar(Ink,10.3f,new(s*26,-11),new(s*40,-11),4.4f,1.5f);
            for (int i=0;i<2;i++)
                frame.Disc(ArmorDetails.Iron,10.4f,new(s*(30.4f+i*8.1f),-6.74f),1.34f,1,ArmorDetails.Mark.Bolt);
            frame.Bar(ArmorDetails.Alloy,8.7f,new(s*39.7f,18.8f),new(s*37.5f,31.8f),1.04f,1.3f);
            frame.Grille(ArmorDetails.Iron,9,3,new(s*35,8),9,22);
            frame.Hinge(new(s*32,27),10,5);
            // Bridge the depth change from the sloping rib to the display.
            // Both signal colors sit in the same pair of recessed sockets.
            frame.Bar(Ink,9.64f,new(s*31.8f,34),new(s*22.2f,44),5.7f,2.3f);
            frame.Bar(Ink,10.74f,new(s*22,39.8f),new(s*22,52.2f),4.8f,3);
            foreach (var state in new[]{gate.On,gate.Off})
            {
                var lens = state==gate.On ? Green : Gold;
                PairAcrossHull(Strip(state,new(s*35,8,9.5f),new(3,17,2),lens));
                PairAcrossHull(Strip(state,new(s*33,-11,10.5f),new(11,2,2),lens));
                PairAcrossHull(Strip(state,new(s*27,39,10),new(4,12,2),lens,s*.77f));
                PairAcrossHull(Strip(state,new(s*22,46,11),new(3,11,2),lens));
            }
            Cowl(arch,new(x,6,0),new(10,47,14),Steel,finish:FinishMap.Bulkhead,profile:Casting);
            Cowl(arch,new(x,-9,0),new(15,16,20),Ink,finish:FinishMap.Carbon,profile:Casting);
            Cowl(arch,new(x,23,0),new(14,15,17),Ink,finish:FinishMap.Radiator)
                .PrintPanel(end:PanelPrint.Engine);
            frame.Hinge(new(x,24),9,4);
            frame.Bar(ArmorDetails.Carbon,8.5f,new(x,-1),new(x,18),5,4);
            frame.Grille(ArmorDetails.Iron,8.8f,5,new(s*17.5f,32),7,4);
            Plating(arch,new(x,-9,0),new(10,12,21),Gold).SetInstanceShaderParameter("hazard_stripes",true);
            PairAcrossHull(Strip(gate.On,new(x,8,9),new(2.5f,17,2),Green));
            PairAcrossHull(Strip(gate.Off,new(x,8,9),new(2.5f,7,2),Gold));
            for (int i=0;i<3;i++)
            {
                float y = -7+8*i;
                // Open guides leave room for the lock to retract between them.
                frame.Bar(Ink,7,new(s*12,y),new(s*19,y),7,2.4f);
                frame.Bar(ArmorDetails.Alloy,7.4f,new(s*12,y-2.8f),new(s*12,y+2.8f),1.3f,2.8f);
                frame.Disc(ArmorDetails.Brass,7.6f,new(s*16,y),.85f,1,ArmorDetails.Mark.Bolt);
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
                locks[2*i].Position = new(-x,-7+8*i,track);
                locks[2*i+1].Position = new(x,-7+8*i,track);
            }
        };
        Fit(arch,frame.Bake());
        Halo(gate.On,Green,88,82,13);
        SignalLight(gate.On,new(0,12,24-track),Green,87);
        return gate;
    }

    private ShaderMaterial _beaconBeam;

    internal MeshInstance3D SignalBeam(Vector3 position)
    {
        // The camera's up axis projects straight up, even on a descent.
        _beaconBeam ??= new ShaderMaterial { Shader=GD.Load<Shader>("res://scripts/world/BeaconBeam.gdshader") };
        return new MeshInstance3D {
            Name="Beam", Position=position, Basis=MissionView3D.RideBasis,
            Mesh=new QuadMesh { Size=new(32,1600), CenterOffset=Vector3.Up*800 },
            MaterialOverride=_beaconBeam, CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
    }

    private RouteSignal Checkpoint()
    {
        var post = new RouteSignal { Name = "Checkpoint" };
        Cowl(post,new(0,5,0),new(22,10,16),Ink,finish:FinishMap.Bulkhead,profile:Casting);
        Cowl(post,new(0,13,0),new(13,16,10),Steel,finish:FinishMap.Radiator,profile:Casting);
        Cowl(post,new(0,21,0),new(18,6,15),Ink,finish:FinishMap.Carbon);
        using var frame = new ArmorDetails(paired:true);
        frame.Grille(ArmorDetails.Iron,8.4f,2,new(0,5),16,4);
        // Recess the check mark and unfold the two reflectors around the lens.
        Sign(post.Off,new(0,14,0),new(13,10,12),Cyan,SignalMark.Up);
        Sign(post.On,new(0,14,0),new(13,10,12),Ice,SignalMark.Check);
        using var cap = new ArmorDetails(paired:true);
        cap.Plate(Steel,2,5,new(-1.5f,0),new(-1.5f,6),new(-.74f,7),new(.74f,7),new(1.5f,6),new(1.5f,0));
        cap.Bar(ArmorDetails.Alloy,2.15f,new(0,2.3f),new(0,5.85f),.8f,.56f);
        cap.Hinge(default,3,1.9f);
        var reflector = cap.Bake();
        var fins = new Node3D[2];
        for (int s=-1;s<=1;s+=2)
        {
            Cowl(post,new(s*8,10,0),new(3,13,7),Steel,s*.18f,FinishMap.Alloy,Collar);
            frame.Hinge(new(s*8,5),8.5f,1.9f);
            frame.Bar(Ink,8,new(s*9,19),new(s*9,23),4,8);
            var fin = new MeshInstance3D { Name=s<0 ? "PortFin" : "StarboardFin",
                Mesh=reflector, MaterialOverride=_hardware, Position=new(s*9,22,6) };
            PairAcrossHull(fin);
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
        Strip(post,new(0,23,0),new(14,2,15.5f),Cyan);
        Strip(post.On,new(0,24,0),new(7,2,7),Ice);
        post.On.AddChild(post.Beam = SignalBeam(new(0,24,0)));
        Halo(post,Cyan,48,40,21);
        Halo(post.On,Cyan,47,46,25);
        SignalLight(post.On,new(0,27,16),Cyan,82);
        return post;
    }

    private RouteSignal ShockTrap()
    {
        var trap = new RouteSignal { Name = "ShockTrap", Scale = Vector3.One * 1.16f };
        Cowl(trap,new(0,-4,0),new(25,8,14),Ink,finish:FinishMap.Radiator,profile:Casting);
        using var baseplate = new ArmorDetails(paired:true);
        using var sleeves = new ArmorDetails(paired:true);
        var rack = new Node3D { Name="Insulators" };
        trap.AddChild(rack);
        var tips = new Node3D { Name="Contacts" };
        trap.On.AddChild(tips);
        for (int i=-1;i<=1;i++)
        {
            Cowl(trap,new(i*8,-1,0),new(7,4,12),Steel,finish:FinishMap.Carbon,profile:Collar);
            float x = i*8;
            baseplate.Bar(Ink,7,new(x-3,-1),new(x+3,-1),2.6f,10);
            sleeves.Bar(Ink,4.7f,new(x,0),new(x-1,5),5.5f,9);
            for (int j=0;j<2;j++)
                sleeves.Bar(j==0 ? ArmorDetails.Alloy : ArmorDetails.Brass,5,
                    new(x-2.7f-j*.46f,1.1f+j*1.9f),new(x+2.2f-j*.46f,2.2f+j*1.9f),.84f,10);
            Cowl(tips,new(x-1.1f,5,0),new(4.4f,7,8),Red,.23f,profile:Collar);
            Strip(tips,new(x-1.75f,8,1),new(3,2.6f,7),new("ffae86"),.23f);
            PairAcrossHull(Strip(trap.On,new(i*8,-4,7.2f),new(5,2,1),Red));
        }
        for (int s=-1;s<=1;s+=2)
        {
            baseplate.Bar(ArmorDetails.Iron,8,new(s*11.6f,-7),new(s*11.6f,-1),2.6f,15);
            baseplate.Disc(ArmorDetails.Alloy,8.5f,new(s*11.6f,-5),.8f,1,ArmorDetails.Mark.Bolt);
            baseplate.Bar(ArmorDetails.Iron,7.35f,new(s*4,-6.7f),new(s*4,-2.36f),1.2f,1);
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
        PairAcrossHull(Strip(trap.Off,new(0,-4,7.2f),new(15,1.5f,1),Cyan));
        Halo(trap.On,Red,58,40,2);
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
        Sign(root,default,new(w,h,22),signal,up ? SignalMark.Launch : SignalMark.Forward);
        Halo(root,signal,w*1.43f,27,4);
        SignalLight(root,new(0,h*.5f+5,15),signal,58);
        var frame = new Scenery();
        for (int i=-1;i<=1;i++)
        {
            float x = i*w*.26f;
            // Different tread materials stay readable with the lights dimmed.
            frame.Part(new(x,h*.4f,0),new(w*.21f,4,18),Steel);
            frame.Part(new(x,h*.4f+1.5f,0),new(w*.16f,2,14),
                up ? ArmorDetails.Brass : source is GrindBoost ? ArmorDetails.Alloy : Ink,
                finish:up ? FinishMap.Grate : source is GrindBoost ? FinishMap.Alloy : FinishMap.Carbon);
            // Shallow traction grooves across each block, behind the arrows.
            if (!up)
                for (int j=-1;j<=1;j++)
                    frame.Part(new(x,h*.4f+2.45f,j*3.4f),new(w*.135f,.42f,.9f),
                        source is GrindBoost ? Steel : ArmorDetails.Iron);
            if (source is GrindBoost)
                PairAcrossHull(Strip(root,new(x,h*.5f,8),new(w*.18f,2,2),Green));
        }
        for (int s=-1;s<=1;s+=2)
        {
            float x = s*(w*.5f-3);
            var collar = up ? ArmorDetails.Brass : source is GrindBoost ? ArmorDetails.Alloy : Steel;
            Cowl(root,new(x,0,0),new(5,h+2,24),Steel,profile:Casting)
                .PrintPanel(end:PanelPrint.Vent,top:PanelPrint.Engine);
            frame.Part(new(x,h*.5f,0),new(3,2.4f,19),collar);
            frame.Part(new(x,0,0),new(3.4f,h*.8f,25),Ink);
            for (int j=-1;j<=1;j+=2)
            {
                frame.Part(new(x,j*h*.425f,0),new(1.47f,1.47f,25.32f),ArmorDetails.Alloy,Mathf.Pi/4);
                frame.Part(new(s*(w*.5f-.15f),j*1.15f,0),new(.84f,.79f,7),collar);
            }
            Strip(root,new(x,0,0),new(2,h*.6f,26),signal);
        }
        frame.Attach(root,Casting,"PadHardware",castShadow:true);
    }
}
