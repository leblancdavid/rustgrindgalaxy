using Godot;
using System.Collections.Generic;
using static ArmorDetails;

public sealed partial class PlaceholderModels
{
    private void FitWarden(WardenRig root, int sector, Color accent)
    {
        root.Mount();
        var enamel = accent.Lerp(Iron,.27f);
        // Tie the guardian's crest to its chassis. Keep the lower edge above the optic.
        int fins = 3+sector;
        using var crest = new ArmorDetails();
        var previous = new Vector2(17,0);
        for (int i=0;i<=fins;i++)
        {
            float a = Mathf.Pi*(i+1)/(fins+1);
            var axis = Vector2.FromAngle(a);
            var bearing = axis*17;
            crest.Bar(Carbon,-2,previous,bearing,3,4);
            crest.Bar(Brass,-1.7f,previous,bearing,1);
            previous = bearing;
            if (i==fins) break;
            var center = new Vector3(20*axis.X,19*axis.Y,-3);
            Hull(root,center,new(4,12,6),accent,a-Mathf.Pi/2);
            crest.Hinge(bearing,1,2.3f);
            crest.Bar(Iron,.6f,axis*19,axis*23,1.4f);
            crest.Bar(Alloy,.9f,axis*20,axis*23,.65f);
            var cross = axis.Orthogonal()*1.8f;
            crest.Bar(enamel,1,axis*23-cross,axis*23+cross,1.35f);
        }
        crest.Plate(Carbon,11,2,new(-4,6),new(0,10),new(4,6),new(0,3));
        crest.Plate(enamel,11.4f,1,new(-3,6),new(0,9),new(3,6),new(0,4));
        crest.Disc(Seal,11.7f,new(0,6.4f),1.6f);
        crest.Disc(Alloy,12,new(0,6.4f),.75f);
        Fit(root,crest.Bake());
        for (int s=-1;s<=1;s+=2)
        {
            using var m = new ArmorDetails();
            Vector2 P(float x,float y) => new(s*x,y);
            switch (sector)
            {
                case 0: // Hydraulic rams inside the striped press heads.
                    m.Bar(Carbon,12,P(25,4),P(25,-13),7,5);
                    m.Bar(Alloy,13,P(25,3),P(25,-13),3);
                    m.Bar(enamel,14,P(21,-9),P(29,-9),3);
                    m.Hinge(P(25,1),13,4);
                    for (int j=0;j<3;j++)
                        m.Bar(Iron,13.3f,P(23,-4-j*1.6f),P(27,-4-j*1.6f),.82f);
                    m.Bar(Iron,15,P(17,-13),P(33,-13),2,4);
                    for (int j=0;j<2;j++) m.Disc(Alloy,15.5f,P(19+j*12,-13),.78f);
                    m.Bar(Carbon,15,P(17,-20),P(33,-20),1.4f,4);
                    break;
                case 1: // Hinged shears, with an exposed cutting edge.
                    m.Bar(Iron,6,P(17,4),P(27,9),6,5);
                    m.Bar(enamel,7,P(27,9),P(25,-7),6,4);
                    m.Bar(Alloy,8,P(25,-7),P(17,-17),3);
                    m.Bar(enamel,7,P(26,-6),P(18,-16),3,2);
                    m.Hinge(P(27,8),9,4.2f);
                    m.Bar(Carbon,8,P(26,4),P(25,-6),2);
                    m.Bar(accent,8.4f,P(26,3),P(25,-4),.85f);
                    m.Hinge(P(25,-6),9,2.4f);
                    for (int k=0;k<3;k++)
                        m.Bar(Alloy,8.7f,P(23-k*2,-9-k*2.5f),P(20-k*2,-8-k*2.5f),1.42f);
                    break;
                case 2: // Stacked spore reservoirs and supply lines.
                    for (int j=0;j<3;j++)
                    {
                        var p = P(22+j%2*5,10-j*9);
                        m.Disc(Carbon,6,p,6,6);
                        m.Disc(enamel,7,p,4.7f,3);
                        m.Bar(Iron,8,p+new Vector2(-4,0),p+new Vector2(4,0),1.8f);
                        m.Disc(Carbon,8.3f,p,2.25f);
                        m.Disc(accent,8.7f,p,1.44f);
                        for (int k=-1;k<=1;k++)
                            m.Disc(Alloy,7.6f,p+new Vector2(k*2,3-k*k),.61f);
                        if (j<2) m.Bar(Brass,7.5f,p+P(0,-4),P(22+(j+1)%2*5,5-j*9),1.4f);
                    }
                    m.Bar(Alloy,9,P(19,12),P(13,7),1.4f);
                    break;
                case 3: // Outboard furnace vents.
                    m.Bar(Carbon,6,P(20,-5),P(25,11),10,6);
                    for (int j=0;j<4;j++)
                    {
                        m.Bar(Iron,7,P(18+j,-6+j*5),P(30+j,-4+j*5),4,3);
                        m.Bar(enamel,8,P(19+j,-5+j*5),P(29+j,-3+j*5),1.3f);
                        m.Bar(Brass,8.3f,P(21+j,-7+j*5),P(27+j,-6+j*5),.75f);
                        m.Disc(Carbon,8.5f,P(30+j,-4+j*5),1.9f);
                        m.Disc(accent,8.8f,P(30+j,-4+j*5),1.06f);
                    }
                    m.Bar(Carbon,8.4f,P(20,-7),P(24,11),1.7f);
                    break;
                case 4:
                    for (int j=-3;j<=3;j++)
                    {
                        var a = Vector2.FromAngle(j*.32f);
                        var p = P(a.X*28,a.Y*28);
                        var t = P(-a.Y*4,a.X*4);
                        m.Bar(Iron,0,p-t,p+t,5,4);
                        m.Bar(enamel,1,p-t*.8f,p+t*.8f,1.6f);
                        var axis = P(a.X,a.Y);
                        m.Bar(Brass,1.3f,p-axis*2.5f,p+axis*2.5f,1.3f);
                        if (j%2==0)
                        {
                            m.Bar(Iron,0,p-axis*5,p+axis*5,1.85f);
                            m.Disc(Carbon,1.5f,p,2.4f);
                            m.Disc(accent,1.8f,p,1.45f);
                        }
                    }
                    break;
                case 5:
                    m.Bar(Carbon,6,P(14,2),P(31,8),8,4);
                    for (int j=0;j<3;j++)
                    {
                        m.Bar(enamel,7,P(18+j*5,1+j*2),P(20+j*5,13+j*3),4,3);
                        m.Bar(Iron,8,P(18+j*5,2+j*2),P(20+j*5,9+j*3),1.5f);
                        var p = P(20+j*5,12+j*3);
                        m.Disc(Carbon,8.4f,p,2.55f);
                        m.Disc(Brass,8.7f,p,1.93f);
                        m.Disc(Alloy,9,p,1.1f);
                        m.Bar(Carbon,8.6f,P(17+j*5,7+j*2),P(21+j*5,6+j*2),1.3f);
                    }
                    m.Hinge(P(21,3),9,4);
                    break;
            }
            Fit(root.Arm(s),m.Bake());
        }
    }

    private void FitDrone(Node3D root, bool guardian)
    {
        using var m = new ArmorDetails();
        for (int s=-1;s<=1;s+=2)
        {
            m.Hinge(new(15*s,2),8,3.4f);
            m.Bar(Alloy,8,new(11*s,8),new(15*s,2),1.1f);
            m.Bar(Carbon,9,new(13*s,-4),new(13*s,-7),7,3);
            m.Bar(Brass,10,new(10*s,-6),new(16*s,-6),1.1f);
            m.Bar(Carbon,10.4f,new(7*s,4),new(10*s,1),2);
            m.Disc(Alloy,10.8f,new(8*s,3),.7f);
            m.Bar(Iron,10.7f,new(8*s,-2),new(6*s,-5),1.5f);
            m.Disc(Brass,9,new(15*s,2),.84f);
            if (!guardian) continue;
            m.Bar(Iron,8,new(18*s,2),new(14*s,16),3,5);
            for (int j=0;j<3;j++)
            {
                m.Bar(Carbon,9,new((13+j*1.4f)*s,15-j*4),new((18+j*1.4f)*s,14-j*4),2.5f);
                m.Bar(Brass,9.5f,new((14+j*1.4f)*s,15-j*4),new((16+j*1.4f)*s,14.5f-j*4),.75f);
            }
            m.Hinge(new(22*s,-5),7,3.7f);
            m.Bar(Brass,8,new(21*s,-5),new(23*s,-5),.92f);
        }
        m.Plate(Iron,10,4,new(-10,3),new(-6,7),new(6,7),new(10,3),new(3,2));
        m.Bar(Alloy,10.4f,new(-6,5),new(5,5),.9f);
        m.Bar(Carbon,10,new(-7,-4),new(7,-4),3,3);
        for (int j=-2;j<=2;j++) m.Bar(Alloy,10.45f,new(j*2,-5),new(j*2+1,-3),.8f);
        Fit(root,m.Bake());
    }

    private readonly Dictionary<MobSpecies,Dictionary<MobJoint,ArrayMesh>> _mobArmor = new();

    private void FitMob(MobShell shell, MobSpecies species)
    {
        if (!_mobArmor.TryGetValue(species,out var meshes))
            _mobArmor[species] = meshes = BuildArmor(species);
        foreach (var (joint,mesh) in meshes) Fit(shell.Joint(joint),mesh);
    }

    private static Dictionary<MobJoint,ArrayMesh> BuildArmor(MobSpecies species)
    {
        var parts = new Dictionary<MobJoint,ArmorDetails>();
        ArmorDetails Mount(MobJoint key)
        {
            if (!parts.TryGetValue(key,out var detail)) parts[key] = detail = new ArmorDetails();
            return detail;
        }
        ArmorDetails Side(int s) => Mount(s==0 ? MobJoint.Frame : s<0 ? MobJoint.Left : MobJoint.Right);
        var m = Mount(MobJoint.Sensor);
        var paint = new Color(species.Shell).Lerp(Iron,.23f);
        var trim = paint.Lerp(Alloy,.56f);
        var dark = paint.Darkened(.48f);
        // Different housings share the lens position authored in MobShapes.
        bool flight = species.Body is MobBody.Wing or MobBody.Moth or MobBody.Ray or MobBody.Rotor;
        bool relic = species.Body is MobBody.Mask or MobBody.Crystal or MobBody.Idol;
        bool organic = species.Body is MobBody.Bloom or MobBody.Fungus or MobBody.Bell or MobBody.Serpent;
        if (organic || relic)
        {
            m.Disc(Seal,10.6f,new(6,2),5,4);
            m.Disc(relic ? Brass : trim,10.9f,new(6,2),4.3f);
            m.Disc(Carbon,11.2f,new(6,2),3.8f);
            m.Bar(Carbon,12.3f,new(4,0),new(4,4),1.8f);
            m.Bar(Carbon,12.3f,new(9.6f,0),new(9.6f,4),1.4f);
            m.Bar(dark,10,new(-5,0),new(5,2),4,4);
        }
        else if (flight)
        {
            m.Plate(dark,11.6f,4,new(-10,1),new(-1,5),new(11,4),new(2,-2));
            m.Bar(trim,12.2f,new(-2,5),new(11,3.6f),1);
            m.Bar(Iron,12.3f,new(2,-1),new(10,1),1.2f);
        }
        else
        {
            m.Plate(Carbon,11.3f,4,new(-8,4),new(-5,6),new(5,6),new(11,4),new(10,-2),new(-5,-3),new(-8,-1));
            m.Plate(paint,12.1f,2,new(-7,4),new(-4,6),new(6,6),new(11,4),new(10,3.5f),new(-4,4));
            m.Bar(trim,12.3f,new(3,4.7f),new(10,3.9f),.55f);
            m.Plate(Iron,12.2f,2,new(1,0),new(10,.7f),new(8,-2.3f),new(3,-2.4f));
            m.Bar(Seal,12.5f,new(3,-.8f),new(8,-.5f),.7f);
            m.Plate(dark,11.55f,1,new(-9,3),new(-5,4),new(0,4),new(1,-2),new(-6,-3));
        }
        m.Bar(Ice,12.5f,new(7.5f,2.8f),new(8.7f,2.8f),.42f);
        m.Disc(Alloy,11.7f,new(2,2),.65f);
        if (species.Attack==MobAttack.Snipe)
        {
            m.Bar(Carbon,7,new(11,1),new(22,1),1.7f);
            m.Bar(Brass,7.6f,new(14,1),new(20,1),.7f);
            for (int j=0;j<2;j++) m.Bar(Iron,8,new(18+j*3,-1),new(18+j*3,3),1.4f);
        }
        else if (species.Attack==MobAttack.Dive)
        {
            m.Plate(paint,3.4f,3,new(11,2),new(16,2.5f),new(21,0),new(15,-2.5f),new(11,-2));
            m.Bar(trim,3.8f,new(13,1.6f),new(20,0),.8f);
        }
        switch (species.Role)
        {
            case MobRole.Heavy:
                m.Plate(trim,12,1,new(-8,1),new(-4,4),new(0,1),new(-4,-2));
                m.Hinge(new(-4,1),12.3f,2.1f);
                var shell = Mount(MobJoint.Frame);
                for (int i=0;i<3;i++)
                {
                    float x = -11+i*7;
                    shell.Bar(dark,11.3f,new(x-1.5f,7),new(x+2,8),1.7f);
                    shell.Bar(i==1 ? Brass : Alloy,11.6f,new(x-2,10),new(x+1.5f,11),1.2f);
                    shell.Disc(Carbon,11.7f,new(x,8),.68f);
                }
                shell.Bar(Iron,12,new(13,-2),new(14,-7),2);
                shell.Bar(Brass,12.3f,new(12,-4),new(15,-5),1);
                break;
            case MobRole.Runner or MobRole.PackRunner:
                for (int j=0;j<2;j++)
                    m.Bar(trim,12,new(-6+j*3,-1.5f),new(-4+j*3,3),1.4f);
                break;
            case MobRole.Swarm:
                m.Hinge(new(-4,1),12,2.8f);
                break;
            default:
                if (relic)
                {
                    m.Plate(Iron,11,5,new(-9,1),new(-3,7),new(2,1),new(-3,-5));
                    m.Plate(Carbon,11.4f,1,new(-7,1),new(-3,5),new(1,1),new(-3,-3));
                    m.Bar(Brass,11.8f,new(-3,-2),new(-3,4),1.1f);
                }
                else if (organic)
                {
                    m.Hinge(new(-2,1),10.5f,3.4f);
                    m.Bar(Brass,11,new(-5,1),new(-8,4),.8f);
                }
                else if (flight)
                {
                    for (int j=0;j<3;j++)
                        m.Bar(Iron,12,new(-5+j*1.6f,1),new(-3+j*1.6f,3.5f),.8f);
                }
                else for (int j=0;j<3;j++)
                    m.Bar(Alloy,12,new(-6+j*2.2f,-1),new(-5+j*2.2f,3),.9f);
                break;
        }

        switch (species.Body)
        {
            case MobBody.Tread:
                m = Mount(MobJoint.Frame);
                m.Bar(Seal,10,new(-13,-7),new(9,-7),8,3);
                for (int j=-1;j<=1;j++)
                {
                    m.Hinge(new(j*8-2,-7),10.3f,3.5f);
                    m.Bar(Brass,11.2f,new(j*8-3,-7),new(j*8-1,-7),.8f);
                    m.Bar(Carbon,8,new(j*4-7,7),new(j*4-5,9),1.7f);
                }
                for (int j=-3;j<=3;j++) m.Bar(Iron,10.5f,new(j*3.5f-3,-11),new(j*3.5f-1,-10),1.3f);
                m = Mount(MobJoint.Shield);
                m.Bar(Carbon,10,new(11,6),new(15,-8),2);
                m.Bar(Iron,10,new(13,5),new(16,-7),3);
                for (int j=0;j<3;j++) m.Bar(Brass,10.6f,new(12+j,3-j*4),new(15+j,2-j*4),1.6f);
                Mount(MobJoint.Frame).Bar(dark,9,new(-9,7),new(5,7),1.4f);
                break;
            case MobBody.Cannon:
            case MobBody.SiegeWalker:
                m = Mount(MobJoint.Barrel);
                bool siege = species.Body==MobBody.SiegeWalker;
                float z = siege ? 10 : 7;
                var rise = siege ? new Vector2(0,4) : Vector2.Zero;
                m.Bar(Carbon,z,new(1,6),new Vector2(12,21)+rise,4,3);
                m.Bar(Alloy,z+.5f,new(2,6),new Vector2(12,21)+rise,1.3f);
                m.Bar(Iron,z+1,new Vector2(6,17)+rise,new Vector2(14,11)+rise,3,2);
                m.Bar(Carbon,z+1,new Vector2(9,22)+rise,new Vector2(17,16)+rise,3,2);
                m.Bar(Brass,z+1.4f,new Vector2(8,20)+rise,new Vector2(16,14)+rise,1);
                for (int j=0;j<3;j++)
                {
                    var band = new Vector2(3.5f+j*1.6f,10+j*2)+rise*.6f;
                    m.Bar(dark,z+.7f,band+new Vector2(-2,1.5f),band+new Vector2(2,-1.5f),1.1f);
                }
                m.Bar(trim,z+1.5f,new Vector2(10,22)+rise,new Vector2(17,17)+rise,.84f);
                m.Hinge(new(1,7),z+1,3.3f);
                m = Mount(MobJoint.Frame);
                if (!siege)
                {
                    m.Bar(Iron,9,new(-12,-9),new(12,-9),2.5f);
                    for (int j=-1;j<=1;j++) m.Hinge(new(j*9,-8),9.5f,2.5f);
                }
                else for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    m.Bar(Iron,8,new(s*10,-5),new(s*12,-10),2);
                    m.Hinge(new(s*10,-5),8,3.4f);
                    m.Bar(Brass,8.5f,new(s*12-3,-10),new(s*12+3,-10),1);
                }
                break;
            case MobBody.Sentry:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    m.Bar(Iron,8,new(-10,s*8),new(10,s*8),3);
                    for (int j=-2;j<=2;j++) m.Bar(Seal,8.5f,new(j*3-1,s*8-1.5f),new(j*3+1,s*8+1.5f),1.4f);
                    for (int end=-1;end<=1;end+=2)
                    {
                        m.Disc(Carbon,8.7f,new(end*9,s*8),1.4f);
                        m.Disc(Brass,9,new(end*9,s*8),.76f);
                    }
                    m.Bar(trim,7.5f,new(-6,s*10),new(6,s*10),.72f);
                }
                break;
            case MobBody.Carrier:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    var hub = new Vector2(s*15,4);
                    m.Hinge(hub,10,5);
                    // The stationary vanes are part of the tilting engine pod.
                    for (int i=0;i<7;i++)
                    {
                        var axis = Vector2.FromAngle(i*Mathf.Tau/7);
                        m.Bar(Carbon,10.85f,hub+axis*1.25f,hub+axis.Rotated(.36f)*3.45f,1);
                    }
                    m.Disc(Brass,11,hub,1.2f);
                    m.Bar(Brass,11,new(s*12,10),new(s*21,10),1.5f);
                    for (int j=0;j<3;j++) m.Bar(Carbon,10.5f,new(s*(12+j*4),10),new(s*(14+j*4),8),1.3f);
                }
                m = Mount(MobJoint.Frame);
                for (int j=-1;j<=1;j++)
                {
                    m.Bar(Carbon,6,new(j*6,-5),new(j*6,-11),3);
                    m.Bar(trim,6.5f,new(j*6-2,-10),new(j*6+2,-10),1);
                    m.Bar(Brass,6.8f,new(j*6,-7),new(j*6,-9),.92f);
                }
                break;
            case MobBody.Rotor:
                m = Mount(MobJoint.Rotor);
                for (int j=0;j<3;j++)
                {
                    var axis = Vector2.FromAngle(Mathf.Pi/2-j*Mathf.Tau/3);
                    var tangent = axis.Orthogonal();
                    m.Bar(Iron,5,axis*5,axis*17,2);
                    m.Bar(trim,5.4f,axis*9+tangent*2,axis*12+tangent*2,1);
                    m.Bar(Carbon,5.4f,axis*18-tangent*4,axis*19+tangent,1.2f);
                    m.Hinge(axis*15,6,2.7f);
                }
                break;
            case MobBody.Wing:
            case MobBody.Ray:
            case MobBody.Moth:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    float h = species.Body==MobBody.Moth ? 15 : 11;
                    var tip = new Vector2(-14,s*h);
                    m.Bar(dark,6,new(-3,s*3),tip,4,3);
                    m.Bar(trim,6.5f,new(-3,s*4),tip,1);
                    m.Hinge(new(-8,s*7),7,2.3f);
                    if (species.Body==MobBody.Moth)
                    {
                        m.Bar(Brass,7,tip,new(-6,s*13),1.4f);
                        var spot = new Vector2(-11,s*13);
                        m.Disc(dark,7.35f,spot,3.5f,3);
                        m.Disc(Brass,7.65f,spot,2.5f);
                        m.Disc(Carbon,7.9f,spot,1.6f);
                        m.Disc(trim,8.2f,spot+new Vector2(.52f,.52f),.68f);
                    }
                    else if (species.Body==MobBody.Ray)
                    {
                        m.Bar(Alloy,6,tip,new(-18,s*13),1.4f);
                        for (int j=0;j<3;j++)
                            m.Bar(dark,5,new(-4+j*3,s*5),new(-7+j*3,s*(9-j*.5f)),1.25f);
                    }
                    else
                    {
                        m.Bar(Iron,6,new(-12,s*7),new(-14,s*13),2);
                        m.Bar(Brass,6.5f,new(-11,s*7),new(-12,s*11),1);
                    }
                }
                break;
            case MobBody.Beast:
            case MobBody.Beetle:
            case MobBody.Crab:
                bool crab = species.Body==MobBody.Crab;
                for (int j=-1;j<=1;j++)
                {
                    if (j==0 && species.Body!=MobBody.Beetle) continue;
                    m = Side(j);
                    float x = j*(crab ? 11 : 8);
                    m.Bar(Alloy,9,new(x,-4),new(x+j*2,-10),1.5f,2);
                    m.Hinge(new(x,-4),9.5f,2.6f);
                    m.Bar(Brass,9.4f,new(x+j-1.5f,-8),new(x+j+1.5f,-8),1);
                    if (crab)
                    {
                        m = Mount(MobJoint.Frame);
                        m.Hinge(new(j*15,3),6,3.6f);
                        m.Bar(Carbon,6,new(j*16,5),new(j*19,11),1.5f);
                        m.Bar(Brass,6.4f,new(j*12,6),new(j*11,10),1);
                        for (int k=0;k<2;k++)
                            m.Bar(Alloy,6.4f,new(j*(16+k),7+k*2),new(j*(18+k),7+k*2),1);
                    }
                    else if (j!=0) m.Bar(Iron,9,new(x-2,-10),new(x+3,-10),2);
                }
                if (species.Body==MobBody.Beetle)
                {
                    m = Mount(MobJoint.Frame);
                    for (int j=0;j<3;j++) m.Bar(dark,9,new(-13+j*4,6),new(-9+j*4,10),1.7f);
                    m.Bar(Iron,6,new(10,3),new(15,11),2);
                    m.Bar(trim,6.4f,new(10,3),new(14,10),.72f);
                    m.Bar(Brass,6,new(-9,12),new(-2,12),1);
                }
                if (species.Body==MobBody.Beast)
                {
                    m = Mount(MobJoint.Frame);
                    m.Bar(Iron,4,new(-19,6),new(-11,2),1.2f);
                    m.Bar(Brass,4.4f,new(-17,3),new(-18,7),1.6f);
                    m.Bar(trim,9,new(9,7),new(13,4),2);
                    m.Plate(dark,10,3,new(8,7),new(13,8),new(16,2),new(12,-2));
                    m.Bar(Brass,11,new(11,6),new(14,1),1.4f);
                }
                break;
            case MobBody.Serpent:
                for (int j=1;j<=4;j++)
                {
                    m = Mount(j>=2 ? MobJoint.Tail : MobJoint.Frame);
                    Vector2 p = new(8-j*7,Mathf.Sin(j*1.65f)*6);
                    Vector2 prev = new(p.X+7,Mathf.Sin((j-1)*1.65f)*6);
                    m.Bar(Carbon,3,p,prev,5,6);
                    m.Bar(Brass,4,p,prev,1);
                    m.Bar(dark,7,p+new Vector2(-2,3),p+new Vector2(2,-3),2);
                    m.Bar(trim,7.2f,p+new Vector2(-3,2),p+new Vector2(-1,4),1.2f);
                    m.Bar(Brass,7.2f,p+new Vector2(-1,4),p+new Vector2(2,2),.85f);
                    m.Hinge(p,7.3f,2.7f-j*.27f);
                }
                break;
            case MobBody.Crystal:
            case MobBody.Mask:
            case MobBody.Idol:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    float x = species.Body==MobBody.Idol ? 15 : 10;
                    if (species.Body==MobBody.Idol) m.Bar(Iron,0,new(s*5,1),new(s*x,1),3,3);
                    float y = species.Body==MobBody.Mask ? 15 : 7;
                    m.Bar(dark,6,new(s*x,-3),new(s*(x+2),y),3,2);
                    m.Bar(Brass,6.4f,new(s*x,0),new(s*(x+2),y),.9f);
                    m.Hinge(new(s*x,-2),7,2.2f);
                    m.Disc(dark,7,new(s*(x+2),y),1.7f);
                    m.Disc(trim,7.4f,new(s*(x+2),y),.9f);
                    var crown = Mount(MobJoint.Frame);
                    float top = species.Body==MobBody.Crystal ? 14 : 11;
                    crown.Bar(dark,8.5f,new(0,top),new(s*4,top-4),1.7f);
                    crown.Bar(Brass,8.7f,new(0,top-2),new(s*2,top-4),.8f);
                }
                m = Mount(MobJoint.Frame);
                if (species.Body==MobBody.Crystal) m.Bar(Ice,5,new(-1,-5),new(-1,-11),1);
                else m.Bar(trim,8,new(0,-5),new(0,-10),2);
                break;
            case MobBody.Fungus:
            case MobBody.Bloom:
            case MobBody.Bell:
                m = Mount(species.Body==MobBody.Bell ? MobJoint.Tail : MobJoint.Crown);
                for (int j=-2;j<=2;j++)
                {
                    if (species.Body==MobBody.Bloom)
                    {
                        var axis = Vector2.FromAngle(Mathf.Pi/2-j*.71f);
                        m.Bar(trim,5,new Vector2(0,2)+axis*6,new Vector2(0,2)+axis*14,1.2f);
                        var gem = new Vector2(0,2)+axis*14;
                        m.Disc(dark,5.4f,gem,2.1f);
                        m.Disc(Brass,5.8f,gem,1.25f);
                    }
                    else if (species.Body==MobBody.Bell)
                    {
                        m.Bar(Iron,4,new(j*5,-1),new(j*5,-8),1.5f);
                        m.Disc(Brass,4,new(j*5,-8),1.3f);
                        m.Bar(dark,4.4f,new(j*5-1,-5),new(j*5+1,-5),1.2f);
                    }
                    else m.Bar(trim,10,new(j*5,6),new(j*6,8),1.5f);
                }
                if (species.Body!=MobBody.Bell) Mount(MobJoint.Frame).Hinge(new(0,-6),6,2.7f);
                if (species.Body==MobBody.Bell) m = Mount(MobJoint.Frame);
                if (species.Body is MobBody.Fungus or MobBody.Bell)
                {
                    m.Bar(dark,10,new(-11,7),new(10,7),1.5f);
                    for (int j=-1;j<=1;j++) m.Bar(trim,10,new(j*5,9),new(j*5+1,12),1.4f);
                    float y = species.Body==MobBody.Fungus ? 15 : 11;
                    for (int k=-1;k<=1;k++)
                    {
                        m.Disc(dark,8,new(k*5,y),1.6f);
                        m.Disc(trim,8.5f,new(k*5,y),.82f);
                    }
                }
                break;
        }
        var meshes = new Dictionary<MobJoint,ArrayMesh>();
        foreach (var (key,detail) in parts)
        {
            using (detail) meshes[key] = detail.Bake();
        }
        return meshes;
    }
}
