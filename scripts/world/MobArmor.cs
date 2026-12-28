using Godot;
using System.Collections.Generic;
using static ArmorDetails;

public sealed partial class PlaceholderModels
{
    // Native hull, undercarriage, trim and crest. A mission override still
    // paints all four slots; only the armor profile is tied to the sector.
    private static readonly RobotPaint[] Wardens =
    [
        new(new("b85430"),new("495462"),new("f6d399"),new("ffaf37")),
        new(new("387d9f"),new("293f67"),new("e2fbff"),new("74edff")),
        new(new("537446"),new("363e39"),new("ffe698"),new("9cef55")),
        new(new("b23925"),new("522625"),new("ffc268"),new("ff6230")),
        new(new("514076"),new("27233d"),new("d4c8f1"),new("bc82ff")),
        new(new("ab622c"),new("442c35"),new("f3b842"),new("ffe7a6"))
    ];

    private void FitWarden(WardenRig root, int sector, RobotPaint paint)
    {
        root.Mount();
        Color accent = paint.Accent;
        var enamel = accent.Lerp(Iron,.27f);
        // The crown, furnace shields and floating fragments have their own
        // bearings, separate from both the muzzle carriages and the eye.
        FitMantle(root,sector,paint);
        using var crest = new ArmorDetails(paired:true);
        crest.Plate(Carbon,11,6,new(-4,6),new(0,10),new(4,6),new(0,3));
        crest.Plate(enamel,11.4f,1,new(-3,6),new(0,9),new(3,6),new(0,4));
        // The brow follows the fixed eye socket. Keep all moving weapons on
        // the existing arm hinges so the warning and press timing stay intact.
        for (int s=-1;s<=1;s+=2)
        {
            Vector2 P(float x,float y) => new(s*x,y);
            crest.Bar(paint.Primary,11.2f,P(3,5),P(10,3.2f),2.35f,4);
            if (sector==1)
            {
                crest.Bar(paint.Secondary,11,P(9,3),P(7,-5),3.1f,5);
                crest.Plate(paint.Trim,11.7f,3,new(s*8-2,-2),new(s*8+2,-2),P(6,-11));
            }
            else if (sector==3)
            {
                crest.Grille(paint.Trim,11.4f,4,P(8,-3.8f),5.7f,4.3f);
            }
            else if (sector==4)
            {
                crest.Bar(paint.Secondary,11.4f,P(9,4),P(5,-8),3.45f,4);
            }
            else if (sector==5)
            {
                crest.Plate(paint.Trim,11.6f,6,P(4,5),P(11,12),P(9,5),P(6,4));
            }
        }
        Fit(root,crest.Bake());
        for (int s=-1;s<=1;s+=2)
        {
            using var m = new ArmorDetails(paired:true);
            Vector2 P(float x,float y) => new(s*x,y);
            FitActuator(root,s,sector,paint);
            switch (sector)
            {
                case 0: // Hydraulic rams inside the striped press heads.
                    m.Bar(Carbon,11,P(15,7),P(35,7),14,12);
                    m.Bar(paint.Primary,12,P(18,9),P(36,9),8,7);
                    m.Bar(Alloy,12,P(35,6),P(35,-14),4,8);
                    m.Bar(Iron,14,P(28,-16),P(39,-16),10,15);
                    m.Bar(Brass,14.5f,P(30,-16),P(39,-16),5,1);
                    for (int j=0;j<4;j++)
                        m.Bar(Seal,12,P(19+j*6,-19),P(19+j*6,-24),4,13);
                    m.Bar(Carbon,12,P(25,4),P(25,-13),7,5);
                    m.Bar(Alloy,13,P(25,3),P(25,-13),3,2);
                    m.Bar(enamel,14,P(21,-9),P(29,-9),3,3);
                    m.Hinge(P(25,1),13,4);
                    m.Bar(Iron,15,P(17,-13),P(33,-13),2,4);
                    for (int j=0;j<2;j++) m.Disc(Alloy,15.5f,P(19+j*12,-13),.78f);
                    m.Bar(Carbon,15,P(17,-20),P(33,-20),1.4f,4);
                    break;
                case 1: // Hinged shears, with an exposed cutting edge.
                    m.Plate(paint.Primary,5,6,P(18,4),P(42,22),P(34,2),P(24,-5));
                    m.Plate(accent,7,4,P(26,5),P(42,22),P(33,5));
                    m.Plate(paint.Trim,10,10,P(23,-4),P(31,1),P(29,-14),P(16,-31));
                    m.Plate(paint.Primary,10.5f,2,P(26,-5),P(31,1),P(29,-13),P(19,-26));
                    m.Bar(Iron,6,P(17,4),P(27,9),6,6);
                    m.Bar(enamel,7,P(27,9),P(25,-7),6,7);
                    m.Bar(Alloy,8,P(25,-7),P(17,-17),3,8);
                    m.Bar(enamel,7,P(26,-6),P(18,-16),3,7);
                    // The exposed pivots pass through both faces of the shears.
                    m.Hinge(P(27,8),9,4.2f,9);
                    m.Hinge(P(25,-6),9,2.4f,9);
                    break;
                case 2: // Stacked spore reservoirs and supply lines.
                    for (int j=0;j<2;j++)
                    {
                        var elbow = P(19+j*12,-20+j*5);
                        var tip = P(24+j*3,-34+j*8);
                        m.Bar(Iron,3,P(22,-6),elbow,4,4);
                        m.Bar(paint.Primary,3,elbow,tip,2.6f,4);
                        m.Disc(paint.Trim,3.4f,tip,1.9f,4);
                    }
                    for (int j=0;j<3;j++)
                    {
                        var p = P(22+j%2*5,10-j*9);
                        m.Disc(Carbon,6,p,6,6);
                        m.Disc(enamel,7,p,4.7f,3);
                        m.Disc(Carbon,8.3f,p,2.25f,2);
                        m.Disc(accent,8.7f,p,1.44f);
                        if (j<2) m.Bar(Brass,7.5f,p+P(0,-4),P(22+(j+1)%2*5,5-j*9),1.4f);
                    }
                    m.Bar(Alloy,9,P(19,12),P(13,7),1.4f);
                    break;
                case 3: // Outboard furnace vents.
                    m.Bar(Carbon,6,P(20,-5),P(25,11),10,6);
                    for (int j=0;j<4;j++)
                    {
                        m.Bar(Iron,7,P(18+j,-6+j*5),P(30+j,-4+j*5),4,7);
                        m.Disc(Carbon,8.5f,P(30+j,-4+j*5),1.9f,8.5f);
                        m.Disc(accent,8.8f,P(30+j,-4+j*5),1.06f);
                    }
                    break;
                case 4:
                    for (int j=-2;j<=2;j++)
                    {
                        var a = Vector2.FromAngle(j*.32f);
                        var p = P(a.X*28,a.Y*28);
                        var t = P(-a.Y*4.9f,a.X*4.9f);
                        m.Bar(j%2==0 ? paint.Primary : Iron,3.5f,p-t*.71f,p+t*.71f,5,4);
                        var axis = P(a.X,a.Y);
                        if (j%2==0)
                        {
                            m.Bar(Iron,2,p-axis*5,p+axis*5,1.85f,2);
                            m.Disc(Carbon,4,p,2.4f);
                            m.Disc(accent,4.3f,p,1.45f);
                        }
                    }
                    break;
                case 5:
                    m.Plate(paint.Primary,4,5,P(18,8),P(39,24),P(33,2),P(21,-5));
                    for (int j=0;j<3;j++)
                    {
                        float x = 23+j*6;
                        m.Plate(j==1 ? paint.Trim : Brass,5,5,P(x-4,4+j*4),P(x+3,11+j*4),P(x+7,-15+j*5),P(x,-10+j*5));
                        m.Bar(Carbon,5.4f,P(x,2+j*4),P(x+5,-11+j*5),1.4f);
                    }
                    m.Bar(Carbon,6,P(14,2),P(31,8),8,6);
                    for (int j=0;j<3;j++)
                    {
                        m.Bar(enamel,7,P(18+j*5,1+j*2),P(20+j*5,13+j*3),4,7);
                        var p = P(20+j*5,12+j*3);
                        m.Disc(Carbon,8.4f,p,2.55f,2);
                        m.Disc(Brass,8.7f,p,1.93f);
                    }
                    m.Hinge(P(21,3),9,4);
                    break;
            }
            Fit(root.Arm(s),m.Bake());
        }
    }

    private void FitDrone(Node3D root, bool guardian,RobotPaint? colors)
    {
        using var m = new ArmorDetails(paired:true);
        for (int s=-1;s<=1;s+=2)
        {
            m.Hinge(new(15*s,2),8,3.4f);
            m.Bar(Carbon,9,new(13*s,-4),new(13*s,-7),7,9);
            m.Disc(Brass,8.5f,new(15*s,2),1.1f);
            if (!guardian) continue;
            m.Bar(Iron,8,new(18*s,2),new(14*s,16),3,5);
            m.Hinge(new(22*s,-5),7,3.7f);
        }
        m.Panel(colors?.Primary ?? Iron,10,4,ArmorDetails.Mark.Runner,new(0,4.66f),new(3,1.85f),
            new(-10,3),new(-7,6.2f),new(-5,7),new(5,7),new(7,6.2f),new(10,3),new(3,2),new(-3,2));
        if (!guardian)
        {
            for (int s=-1;s<=1;s+=2)
            {
                m.Plate(colors?.Primary ?? Iron,6,6,new(s*11,6),new(s*13,9),new(s*17.8f,13),
                    new(s*19.5f,13.5f),new(s*20,12.2f),new(s*18.9f,9.6f),new(s*14,5));
            }
        }
        m.Grille(colors?.Trim ?? Iron,10.2f,4,new(0,-4.5f),12,3.6f);
        Fit(root,m.Bake());
    }

    // Vertex paint is baked into each rigid assembly. Keep two liveries of
    // the same unit independent, while members of one pack reuse the mesh.
    private readonly Dictionary<(MobSpecies,RobotPaint),Dictionary<MobJoint,ArrayMesh>> _mobArmor = new();

    private void FitMob(MobShell shell, MobSpecies species,RobotPaint colors)
    {
        if (!_mobArmor.TryGetValue((species,colors),out var meshes))
            _mobArmor[(species,colors)] = meshes = BuildArmor(species,colors);
        foreach (var (joint,mesh) in meshes) Fit(shell.Joint(joint),mesh);
    }

    private static Dictionary<MobJoint,ArrayMesh> BuildArmor(MobSpecies species,RobotPaint colors)
    {
        var parts = new Dictionary<MobJoint,ArmorDetails>();
        ArmorDetails Mount(MobJoint key)
        {
            if (!parts.TryGetValue(key,out var detail)) parts[key] = detail = new ArmorDetails(paired:true);
            return detail;
        }
        ArmorDetails Side(int s) => Mount(s==0 ? MobJoint.Frame : s<0 ? MobJoint.Left : MobJoint.Right);
        var m = Mount(MobJoint.Sensor);
        var paint = colors.Primary.Lerp(Iron,.12f);
        var trim = colors.Trim.Lerp(Alloy,.21f);
        var dark = colors.Secondary;
        var bright = colors.Accent;
        // Different housings share the lens position authored in MobShapes.
        var housing = MobShapes.Housing(species.Body);
        var marking = species.Role switch
        {
            MobRole.Runner or MobRole.PackRunner => ArmorDetails.Mark.Runner,
            MobRole.Heavy or MobRole.Swarm => ArmorDetails.Mark.None,
            _ => ArmorDetails.Mark.Intake
        };
        if (housing is SensorHousing.Organic or SensorHousing.Relic)
        {
            bool relic = housing==SensorHousing.Relic;
            m.Disc(Seal,10.6f,new(6,2),5,11);
            m.Disc(relic ? Brass : trim,10.9f,new(6,2),4.3f,mark:ArmorDetails.Mark.Bezel);
            m.Disc(Carbon,11.2f,new(6,2),3.8f);
            m.Bar(dark,10,new(-5,0),new(5,2),4,7);
        }
        else if (housing==SensorHousing.Scanner)
        {
            // Leave the optic clear through the scanner's full travel.
            m.Plate(Seal,11.1f,4,new(-9,3),new(-6,5),new(8,5),new(11,1),new(8,-4),new(-6,-4),new(-9,-2));
            m.Grille(paint,11.5f,1,new(-4,.6f),9,6);
            for (int s=-1;s<=1;s+=2)
                m.Bar(paint,11.8f,new(5+s*3.45f,-2.9f),new(5+s*3.45f,4.86f),2.24f,3);
        }
        else if (housing==SensorHousing.Rangefinder)
        {
            // An offset rangefinder on a sliding carriage, with a brass focus ring.
            m.Panel(dark,10.5f,4,marking,new(-3.3f,1.3f),new(4.6f,2.4f),
                new(-9,3),new(-6,5),new(7,5),new(7,-2),new(-7,-2));
            m.Disc(Seal,10.9f,new(7,2),5.26f,4);
            m.Disc(Brass,11.14f,new(7,2),4.64f);
            m.Disc(Iron,11.43f,new(7,2),4.02f,mark:ArmorDetails.Mark.Bezel);
            m.Disc(Seal,11.62f,new(7,2),3.31f);
        }
        else if (housing==SensorHousing.Hunter)
        {
            // Low brow and an undercut jaw. The tooth projects below the
            // eye without covering the illuminated strip at full pitch.
            m.Plate(Seal,11,4,new(-8,3),new(-2,6),new(11,4),new(10,0),new(6,-3),new(-5,-2));
            m.Panel(dark,11.53f,2,marking,new(-2.8f,1.35f),new(3.8f,2.6f),
                new(-10,3),new(-6,5),new(1,5),new(3,-1),new(-3,-3),new(-9,-1));
            m.Plate(paint,12.14f,2,new(-5,6),new(1,7),new(12,4),new(10,3.45f),new(1,4.5f));
            m.Plate(trim,11.9f,2,new(4,-.49f),new(10,.25f),new(8,-3),new(5,-3.3f));
            if (species.Body==MobBody.Beast)
                m.Plate(bright,12.3f,2,new(8,-.86f),new(11,0),new(9,-5));
        }
        else if (housing==SensorHousing.Flight)
        {
            m.Plate(Seal,11.12f,4,new(-9,1),new(-1,5),new(11,4),new(11,.2f),new(2,-2));
            m.Plate(paint,11.6f,3,new(-9,1),new(-1,5),new(4,4),new(2,-2),new(-4,-1));
        }
        else
        {
            m.Plate(Carbon,11.3f,4,new(-8,4),new(-5,6),new(5,6),new(11,4),new(10,-2),new(-5,-3),new(-8,-1));
            m.Plate(paint,12.1f,2,new(-7,4),new(-4,6),new(6,6),new(11,4),new(10,3.5f),new(-4,4));
            m.Plate(Iron,12.2f,2,new(1,0),new(10,.7f),new(8,-2.3f),new(3,-2.4f));
            m.Panel(dark,11.55f,1,marking,new(-3.5f,.7f),new(3.8f,2.5f),
                new(-9,3),new(-5,4),new(0,4),new(1,-2),new(-6,-3));
        }
        if (species.Attack==MobAttack.Snipe)
        {
            m.Bar(Carbon,6.4f,new(11,1),new(22,1),1.7f);
            m.Bar(Iron,7.6f,new(21,-1.2f),new(21,3.2f),2.4f,3);
        }
        else if (species.Attack==MobAttack.Dive)
        {
            m.Plate(paint,3.4f,4,new(11,2),new(16,2.5f),new(21,0),new(15,-2.5f),new(11,-2));
        }
        switch (species.Role)
        {
            case MobRole.Heavy:
                m.Plate(trim,12,4,new(-8,1),new(-4,4),new(0,1),new(-4,-2));
                m.Hinge(new(-4,1),12.3f,2.1f);
                break;
            case MobRole.Swarm:
                m.Disc(dark,12,new(-4,1),2.8f,5);
                m.Disc(Alloy,12.25f,new(-4,1),2.1f);
                break;
            default:
                if (housing==SensorHousing.Relic)
                {
                    m.Plate(Iron,11,5,new(-9,1),new(-3,7),new(2,1),new(-3,-5));
                    m.Plate(Carbon,11.4f,1,new(-7,1),new(-3,5),new(1,1),new(-3,-3));
                    m.Disc(Brass,11.6f,new(-3,1),1.5f);
                }
                else if (housing==SensorHousing.Organic)
                    m.Hinge(new(-2,1),10.5f,3.4f);
                break;
        }

        switch (species.Body)
        {
            case MobBody.Tread:
                m = Mount(MobJoint.Frame);
                // Canted exhausts sit behind the suspension on the plow.
                for (int j=0;j<2;j++)
                {
                    var elbow = new Vector2(-8-j*3,4);
                    var pipe = new Vector2(-11-j*3,11+j*2);
                    m.Bar(Iron,2,elbow,pipe,3,4);
                    m.Bar(Brass,2.5f,pipe+new Vector2(-1.6f,-.6f),pipe+new Vector2(1.6f,.6f),1.25f,5);
                }
                m.Bar(Seal,10,new(-13,-7),new(9,-7),8,4);
                for (int j=-1;j<=1;j++)
                {
                    var wheel = Mount(MobShapes.Wheel(j));
                    var axle = MobShapes.Axle(j);
                    wheel.Disc(Iron,10.3f,axle,3.84f,2);
                    wheel.Disc(Carbon,10.55f,axle,3.22f);
                    for (int k=0;k<3;k++)
                    {
                        var dir = Vector2.FromAngle(k*Mathf.Tau/3+j*.72f);
                        wheel.Bar(k==0 ? Brass : trim,10.83f,axle+.65f*dir,axle+3.5f*dir,1.25f);
                    }
                    wheel.Disc(Alloy,11,axle,1.49f);
                    wheel.Disc(Seal,11.3f,axle,.8f);
                }
                m.Bar(Carbon,10.5f,new(-13,-11),new(9,-11),1.34f,4);
                m.Bar(Carbon,9.5f,new(-13,-2),new(9,-2),2.6f,4);
                m = Mount(MobJoint.Shield);
                m.Bar(Iron,9,new(11.5f,6),new(15,-8),3.6f,3);
                if (species.Attack == MobAttack.Ram)
                    for (int j=0;j<3;j++)
                        m.Plate(trim,7,12,new(14+j,6-j*5),new(19+j,5-j*5),new(16+j,2-j*5));
                else m.Hinge(new(13,-1),11,2.45f);
                break;
            case MobBody.Cannon:
            case MobBody.SiegeWalker:
                m = Mount(MobJoint.Barrel);
                bool siege = species.Body==MobBody.SiegeWalker;
                // The walker brace swings past the heavy armor at Z = ±10.
                float z = siege ? 10.3f : 7;
                var rise = siege ? new Vector2(0,4) : Vector2.Zero;
                m.Bar(Carbon,z,new(1,6),new Vector2(9,15)+rise,4,4);
                m.Plate(Iron,z+.5f,3,new Vector2(5,16.2f)+rise,new Vector2(5.5f,18)+rise,
                    new Vector2(7.1f,18)+rise,new Vector2(13.6f,13.4f)+rise,new Vector2(14,12)+rise,
                    new Vector2(12.6f,10.3f)+rise,new Vector2(6,14.6f)+rise);
                m.Hinge(new(1,7),z+1,3.3f);
                if (!siege)
                {
                    // Stowed stabilizer and a hinged feed hopper behind the breech.
                    m = Mount(MobJoint.Frame);
                    m.Plate(dark,4,8,new(-18.6f,6.4f),new(-18,8),new(-10,7),new(-7,0),
                        new(-13,-2),new(-15,-1),new(-17.5f,3.5f));
                    m.Bar(trim,4.25f,new(-18.1f,7.6f),new(-10.1f,6.6f),1.05f,9);
                    m.Hinge(new(-12,2),5,2.2f);
                    m.Plate(paint,3,5,new(-10,-2),new(-8.5f,-5),new(-16.3f,-11.9f),
                        new(-18.5f,-11.9f),new(-19,-10.4f),new(-17.5f,-8.4f));
                    m.Bar(Carbon,3.4f,new(-18.7f,-11.4f),new(-15.84f,-11.4f),1.5f,7);
                    m.Bar(Iron,9,new(-12,-9),new(12,-9),2.5f,3);
                    for (int j=-1;j<=1;j++) m.Hinge(new(j*9,-8),9.5f,2.5f);
                }
                else for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    m.Bar(paint,4,new(s*10,0),new(s*18,-5),5,6);
                    m.Bar(Carbon,3.6f,new(s*18,-5),new(s*16,-10),4,4);
                    m.Hinge(new(s*18,-5),5,2.9f);
                    m.Bar(Iron,8.3f,new(s*10,-5),new(s*12,-10),2,2);
                    m.Hinge(new(s*10,-5),8,3.4f);
                }
                break;
            case MobBody.Sentry:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    m.Bar(paint,4,new(10,s*8),new(17,s*12),3.5f,5);
                    m.Bar(bright,4.4f,new(16,s*12),new(19,s*16),1.8f);
                    m.Grille(dark,8.85f,4,new(0,s*8),14,3.8f);
                    m.Bar(Iron,3,new(12,s*9),new(19,s*14),2.5f,4);
                    m.Disc(Carbon,4,new(17,s*13),1.86f);
                    m.Disc(Brass,4.3f,new(17,s*13),1.09f);
                    if (species.Attack==MobAttack.Pulse)
                    {
                        for (int j=-2;j<=2;j++)
                            m.Bar(Brass,4,new(j*3,s*9),new(j*3,s*(12.5f-j*j*.41f)),1.75f,5);
                    }
                    else
                    {
                        var tip = new Vector2(-16,s*13);
                        m.Bar(Iron,2,new(-9,s*9),tip,3,4);
                        m.Disc(Brass,2.5f,tip,1.56f,2.5f);
                    }
                }
                break;
            case MobBody.Carrier:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    var hub = new Vector2(s*15,4);
                    m.Bar(dark,4,hub,new(s*24,11),5,6);
                    m.Bar(paint,4,new(s*24,10),new(s*25,16),4,5);
                    m.Disc(Seal,10,hub,5.6f,3);
                    m.Disc(trim,10.25f,hub,5.1f);
                    m.Disc(Carbon,10.45f,hub,4.4f);
                    var fan = Mount(s<0 ? MobJoint.PortFan : MobJoint.StarboardFan);
                    for (int i=0;i<5;i++)
                    {
                        var axis = Vector2.FromAngle(i*Mathf.Tau/5);
                        var vane = axis.Rotated(.38f*s);
                        fan.Bar(i==0 ? Brass : Alloy,10.86f,hub+axis,hub+vane*3.95f,1.53f,.52f);
                    }
                    fan.Disc(Iron,11.24f,hub,1.62f);
                    fan.Disc(Brass,11.5f,hub,.91f);
                }
                m = Mount(MobJoint.Frame);
                for (int j=-1;j<=1;j++) m.Bar(Carbon,4.5f,new(j*6,-5),new(j*6,-11),3,2);
                break;
            case MobBody.Rotor:
                m = Mount(MobJoint.Rotor);
                for (int j=0;j<3;j++)
                {
                    var axis = Vector2.FromAngle(Mathf.Pi/2-j*Mathf.Tau/3);
                    var tangent = axis.Orthogonal();
                    m.Bar(Iron,5,axis*5,axis*17,2,3);
                    m.Hinge(axis*15,6,2.7f);
                    m.Bar(paint,2,axis*17,axis*19+tangent*6,3.1f,4);
                    m.Plate(paint,2.5f,4,axis*16-tangent*3,axis*23+tangent,axis*21+tangent*10,axis*18+tangent*4);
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
                    m.Bar(dark,6,new(-3,s*3),tip,4,4);
                    m.Hinge(new(-8,s*7),7,2.3f);
                    if (species.Body==MobBody.Moth)
                    {
                        var feeler = new Vector2(14,s*10);
                        var end = new Vector2(19,s*12);
                        var antenna = Mount(MobJoint.Frame);
                        antenna.Bar(dark,1,new(7,s*4),feeler,1.2f);
                        antenna.Bar(trim,1,feeler,end,1.1f);
                        antenna.Disc(bright,1.4f,end,1.6f,2);
                        // Leave the veins to the membrane finish.
                        var spot = new Vector2(-11,s*13);
                        m.Disc(dark,7.35f,spot,3.5f,3);
                        m.Disc(trim,7.55f,spot,1.85f);
                    }
                    else if (species.Body==MobBody.Ray)
                    {
                        m.Bar(paint,3,new(-13,s*12),new(-23,s*19),2.7f,3);
                    }
                    else
                    {
                        m.Bar(paint,4,new(-3,s*5),new(-17,s*13),4,6);
                        m.Bar(trim,3,new(-16,s*13),new(-22,s*19),2.4f,3);
                        m.Bar(dark,4,new(-16,s*13),new(-23,s*14),2,4);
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
                    m.Bar(Alloy,8.6f,new(x,-4),new(x+j*2,-10),1.5f,3);
                    m.Hinge(new(x,-4),9.5f,2.6f);
                    if (crab)
                    {
                        m.Bar(dark,2,new(x,-4),new(j*18,-6),3,4);
                        m.Bar(trim,2,new(j*18,-6),new(j*21,-11),2,2);
                        m = Mount(MobJoint.Frame);
                        m.Hinge(new(j*15,3),7.4f,3.6f);
                        m = Mount(j<0 ? MobJoint.LeftClaw : MobJoint.RightClaw);
                        m.Bar(Carbon,6,new(j*15,3),new(j*19,11),2.65f);
                        m.Bar(paint,4,new(j*19,11),new(j*17,16),4.1f,5);
                        m.Bar(bright,4.4f,new(j*17,16),new(j*13.7f,13),1.85f);
                    }
                    else if (j!=0) m.Bar(Iron,9,new(x-2,-10),new(x+3,-10),2,2);
                }
                if (species.Body==MobBody.Beetle)
                {
                    m = Mount(MobJoint.Frame);
                    m.Plate(paint,4,3,new(12.5f,9.4f),new(17,14.9f),new(20.9f,16.75f),
                        new(20.4f,14.1f),new(16.4f,8.5f),new(14,7.7f));
                    for (int s=-1;s<=1;s+=2)
                    {
                        m.Bar(Iron,4,new(4,8),new(8+s*3,15),1.3f,2);
                        m.Disc(trim,4.4f,new(8+s*3,15),1.36f);
                    }
                }
                if (species.Body==MobBody.Beast)
                {
                    m = Mount(MobJoint.Frame);
                    m.Plate(dark,10,3,new(8,7),new(11.3f,8),new(13.2f,7.2f),new(15.5f,3.4f),
                        new(15.6f,1.2f),new(12,-2));
                    if (species.Attack==MobAttack.Pounce)
                    {
                        m.Plate(dark,4,3,new(4,8),new(1.2f,15.7f),new(1.1f,20),new(3.6f,18.1f),
                            new(6.7f,12.4f),new(7.4f,8));
                        m.Plate(paint,3,4,new(3,6),new(-3.8f,13),new(-6.1f,18.7f),
                            new(-2.5f,17.3f),new(3.7f,12.7f),new(6,8.1f));
                        m.Plate(trim,3.22f,1,new(2.8f,10),new(-3.84f,16.3f),new(1.42f,13.1f));
                    }
                    else m.Plate(trim,6,4,new(10,1),new(14,-1),new(21,1),new(16,-4),new(12,-4));
                    for (int j=0;j<3;j++)
                    {
                        float x = -j*4;
                        m.Plate(dark,2,4,new(x+2,5),new(x-2,4),new(x-4.8f,10.8f-j),
                            new(x-1,9.8f-j),new(x+1,8.3f-j));
                    }
                }
                break;
            case MobBody.Serpent:
                for (int j=1;j<=4;j++)
                {
                    m = Mount(MobShapes.SerpentJoint(j));
                    Vector2 p = MobShapes.SerpentSegment(j);
                    Vector2 prev = MobShapes.SerpentSegment(j-1);
                    m.Bar(Carbon,3,p,prev,5,6);
                    m.Hinge(p,7.3f,2.7f-j*.27f);
                    m.Bar(paint,1,p,p+new Vector2(-3,10-j),3,4);
                    if (j==4)
                    {
                        m.Bar(dark,1,p,new(-25,7),3,3);
                        m.Bar(bright,1.5f,new(-25,7),new(-24,12),1.65f);
                    }
                }
                break;
            case MobBody.Crystal:
            case MobBody.Mask:
            case MobBody.Idol:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    float x = species.Body==MobBody.Idol ? 15 : 10;
                    if (species.Body==MobBody.Idol) m.Bar(Iron,2,new(s*5,1),new(s*x,1),3,3);
                    float y = species.Body==MobBody.Mask ? 15 : 7;
                    m.Bar(dark,6,new(s*x,-3),new(s*(x+2),y),3,4);
                    m.Hinge(new(s*x,-2),7,2.2f);
                    m.Disc(dark,7,new(s*(x+2),y),1.7f,2);
                    m.Disc(trim,7.2f,new(s*(x+2),y),1.1f);
                }
                break;
            case MobBody.Fungus:
            case MobBody.Bloom:
                // Spots follow the curved cap in Enamel.
                Mount(MobJoint.Frame).Hinge(new(0,-6),6,2.7f);
                if (species.Body==MobBody.Fungus) break;
                m = Mount(MobJoint.Crown);
                for (int j=-2;j<=2;j++)
                {
                    var axis = Vector2.FromAngle(Mathf.Pi/2-j*.71f);
                    var gem = new Vector2(0,2)+axis*14;
                    m.Disc(dark,4,gem,2.1f,3);
                    m.Disc(Brass,4.2f,gem,1.25f);
                }
                break;
            case MobBody.Bell:
                var tail = Mount(MobJoint.Tail);
                m = Mount(MobJoint.TailTip);
                for (int j=-2;j<=2;j++)
                {
                    tail.Bar(Iron,3.5f,new(j*5,-1),new(j*5,-8),1.5f,3);
                    m.Disc(Brass,4,new(j*5,-8),1.54f,4);
                    var tip = new Vector2(j*6,-16+Mathf.Abs(j)*1.6f);
                    m.Bar(paint,2,new(j*5,-8),tip,2.14f,3);
                    m.Disc(bright,2.4f,tip,1.11f);
                    var end = tip+new Vector2(j*2,-5+j*j*.63f);
                    m.Bar(trim,1.5f,tip,end,1.06f,2);
                    m.Disc(paint,2.4f,end,1.52f,2);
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
