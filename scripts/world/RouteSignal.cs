using Godot;

// The mission owns the state. Both presentations stay mounted so a change is immediate.
internal partial class RouteSignal : Node3D
{
    internal readonly Node3D On = new() { Name = "On", Visible = false };
    internal readonly Node3D Off = new() { Name = "Off" };
    internal RouteSignal()
    {
        AddChild(On);
        AddChild(Off);
    }

    internal void ShowState(bool enabled)
    {
        if (On.Visible == enabled) return;
        On.Visible = enabled;
        Off.Visible = !enabled;
    }
}

public sealed partial class PlaceholderModels
{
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
        for (int s=-1;s<=1;s+=2)
        {
            int x = 21*s;
            Hull(gate,new(x,6,-7),new(10,47,13),Steel);
            Hull(gate,new(x,-9,-5),new(15,16,19),Ink);
            Hull(gate,new(x,23,-5),new(14,15,16),Ink);
            frame.Bar(ArmorDetails.Alloy,2,new(x,0),new(x,18),5);
            frame.Hinge(new(x,24),4,4);
            for (int i=0;i<3;i++) frame.Bar(Gold,5,new(x-4,-14+i*4),new(x+4,-11+i*4),2);
            Strip(gate.On,new(x,8,3),new(2.5f,17,2),Green);
            Strip(gate.Off,new(x,8,3),new(2.5f,7,2),Gold);
            Strip(gate.Off,new(0,28,3),new(12,2,2),Gold,s*.68f);
            for (int i=-1;i<=1;i++)
                Strip(gate.On,new(i*9,28+s*2,3),new(6,2,2),Green,-s*.72f);
            for (int i=0;i<3;i++)
                Hull(gate.Off,new(s*6,-6+8*i,-5),new(13,6,4),Steel,s*.19f);
        }
        Fit(gate,frame.Bake());
        Halo(gate.On,Green,88,82,13);
        gate.On.AddChild(new OmniLight3D { Position = new(0,12,24), LightColor = Green,
            OmniRange = 87, OmniAttenuation = .28f, LightEnergy = 4, LightSpecular = .32f });
        return gate;
    }

    private RouteSignal Checkpoint()
    {
        var post = new RouteSignal { Name = "Checkpoint" };
        Hull(post,new(0,5,0),new(22,10,16),Ink);
        Hull(post,new(0,13,0),new(13,16,10),Steel);
        Hull(post,new(0,21,0),new(18,6,15),Ink);
        for (int s=-1;s<=1;s+=2)
        {
            Hull(post,new(s*8,10,0),new(3,13,7),Steel,s*.18f);
            Strip(post.Off,new(s*3,14,6),new(7,2,1),Cyan,-s*.68f);
            Strip(post.On,new(s*4,45,0),new(1.5f,42,2),Cyan);
            Strip(post.On,new(s*4,69,0),new(10,2,2),Cyan,-s*.65f);
            Strip(post.On,new(s*4,62,0),new(10,2,2),Cyan,-s*.65f);
        }
        Strip(post,new(0,23,5),new(14,2,4),Cyan);
        Strip(post.On,new(-3,13,6),new(5,2,2),Ice,-.76f);
        Strip(post.On,new(2,14,6),new(10,2,2),Ice,.84f);
        Halo(post,Cyan,48,40,21);
        Halo(post.On,Cyan,47,89,44);
        return post;
    }

    private RouteSignal ShockTrap()
    {
        var trap = new RouteSignal { Name = "ShockTrap" };
        Hull(trap,new(0,-4,0),new(25,8,14),Ink);
        for (int i=-1;i<=1;i++)
        {
            Hull(trap,new(i*8,-1,0),new(7,4,12),Steel);
            Hull(trap.On,new(i*8,4,0),new(5,10,9),Red,.28f);
            Strip(trap.On,new(i*8-1,8,3),new(3,3,5),new("ffae86"),.28f);
            Strip(trap.On,new(i*8,-4,8),new(5,2,1),Red);
            Hull(trap.Off,new(i*8,1,0),new(5,2,9),Ink);
        }
        Strip(trap.Off,new(0,-4,8),new(15,1.5f,1),Cyan);
        Halo(trap.On,Red,50,34,2);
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
        Halo(root,signal,w*2,40,4);
        for (int i=-1;i<=1;i++)
        {
            float x = i*w*.26f;
            Hull(root,new(x,h*.4f,0),new(w*.21f,4,21),Steel);
            for (int side=-1;side<=1;side+=2)
            {
                var point = up ? new Vector3(x+side*2,0,12) : new Vector3(x,side*2,12);
                Strip(root,point,new(6,2,2),signal,-side*.76f);
                if (source is GrindBoost)
                    Strip(root,new(x,h*.5f,side*8),new(w*.18f,2,2),Green);
            }
        }
        for (int s=-1;s<=1;s+=2)
        {
            float x = s*(w*.5f-3);
            Hull(root,new(x,0,0),new(5,h+2,24),Steel);
            Strip(root,new(x,0,13),new(2,h*.6f,1),signal);
        }
    }
}
