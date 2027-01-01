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

    internal static Color TrophyLight(int sector) => Wardens[sector].Accent;

    private void FitWarden(WardenRig root, int sector, RobotPaint paint)
    {
        root.Mount();
        Color accent = paint.Accent;
        var enamel = accent.Lerp(Iron,.27f);
        // The crown, furnace shields and floating fragments have their own
        // bearings, separate from both the muzzle carriages and the eye.
        FitMantle(root,sector,paint);
        root.Eye.SetInstanceShaderParameter("aperture_kind",sector switch { 1=>1, 2 or 5=>4, 3=>2, 4=>3, _=>0 });
        using var crest = new ArmorDetails(paired:true);
        crest.TrimmedPlate(Carbon,Brass,11.6f,6,new(-4.5f,6),new(0,10.5f),new(4.5f,6),new(0,2.65f));
        crest.Jewel(enamel,11.54f,new(0,3.5f),new(0,9.44f),6.5f,1.53f);
        // The brow follows the fixed eye socket. Keep all moving weapons on
        // the existing arm hinges so the warning and press timing stay intact.
        for (int s=-1;s<=1;s+=2)
        {
            Vector2 P(float x,float y) => new(s*x,y);
            crest.Bar(paint.Primary,11.2f,P(2,4.2f),P(10,5.5f),2.35f,4);
            crest.Bar(paint.Trim,11.48f,P(3.3f,4.88f),P(8.9f,5.79f),.58f,.64f);
            crest.Bar(Iron,10.4f,P(0,-7),P(5,-7),1.1f,4);
            crest.Bar(Brass,10.6f,P(5,-7),P(7,-5),1.14f,3);
            if (sector==1)
            {
                crest.Bar(paint.Secondary,11,P(9,3),P(7,-5),3.1f,5);
                crest.Plate(paint.Trim,11.7f,3,new(s*8-2,-2),new(s*8+2,-2),P(6,-11));
                crest.Jewel(accent,11.64f,P(8,-2.5f),P(6.5f,-9),1.96f,.76f);
            }
            else if (sector==3)
            {
                crest.Grille(paint.Trim,11.4f,4,P(8,-3.8f),5.7f,4.3f);
            }
            else if (sector==4)
            {
                crest.Bar(paint.Secondary,11.4f,P(9,4),P(5,-8),3.45f,4);
                crest.Bar(paint.Trim,11.64f,P(8.3f,.5f),P(5.35f,-7),.65f);
            }
            else if (sector==5)
            {
                crest.Plate(paint.Trim,11.6f,6,P(4,5),P(11,12),P(9,5),P(6,4));
            }
        }
        Fit(root,crest.Bake());
        var wheel = DriveWheel(paint);
        for (int s=-1;s<=1;s+=2)
        {
            using var m = new ArmorDetails(paired:true);
            Vector2 P(float x,float y) => new(s*x,y);
            FitActuator(root,s,sector,paint,wheel);
            switch (sector)
            {
                case 0: // Hydraulic rams inside the striped press heads.
                    m.Bar(Carbon,11,P(15,7),P(35,7),14,12);
                    m.TrimmedPlate(paint.Primary,Brass,12,7,P(18,5),P(18,13),P(34,13),P(36,11),P(36,6.5f),P(34.5f,5));
                    m.Grille(paint.Secondary,12.3f,1,P(26.5f,9),8.7f,4.7f);
                    m.Disc(Alloy,12.36f,P(33.2f,9),1.38f,1,ArmorDetails.Mark.Bolt);
                    m.Bar(Iron,12,P(35,6),P(35,-14),4,8);
                    m.Bar(Alloy,12.14f,P(35,5),P(35,-11),1.95f,1);
                    for (int j=0;j<2;j++)
                    {
                        m.Bar(Carbon,12.45f,P(32.1f,2-j*11),P(37.9f,2-j*11),2.8f,12.45f);
                        m.Bar(Brass,12.68f,P(32,2-j*11),P(38,2-j*11),1.1f,12.68f);
                    }
                    m.Plate(Iron,14,15,P(28,-11),P(37,-11),P(39,-13),P(39,-19),P(37,-21),P(28,-21));
                    m.Grille(Brass,14.65f,1,P(35.8f,-16),5.9f,6.4f);
                    for (int j=0;j<4;j++)
                        m.Bar(Seal,12,P(19+j*6,-19),P(19+j*6,-24),4,13);
                    m.Bar(Carbon,12,P(25,4),P(25,-13),7,5);
                    m.Bar(Alloy,13,P(25,3),P(25,-13),3,2);
                    m.Bar(Carbon,14,P(21,-9),P(29,-9),3,3);
                    m.Strip(accent,14.24f,P(22,-9),P(28,-9),1.2f);
                    m.Hinge(P(25,1),13,4);
                    m.Bar(Iron,15,P(16.2f,-13),P(33,-13),2,15);
                    for (int j=0;j<2;j++) m.Disc(Alloy,15.5f,P(19+j*12,-13),.86f,1,ArmorDetails.Mark.Bolt);
                    m.Bar(Carbon,15,P(16.2f,-20),P(33,-20),1.4f,15);
                    break;
                case 1: // Hinged shears, with an exposed cutting edge.
                    m.Plate(paint.Primary,5,6,P(18,4),P(42,22),P(34,2),P(24,-5));
                    m.TrimmedPlate(paint.Secondary,Alloy,7,4,P(23,7),P(42,22),P(34,2),P(26,-2));
                    m.Jewel(accent,6.96f,P(27,4),P(41,20.9f),6.72f,1.54f);
                    m.Plate(Iron,7.8f,8,P(23,-4),P(31,1),P(29,-14),P(16,-31));
                    m.TrimmedPlate(paint.Trim,accent,10,5,P(23,-4),P(31,1),P(29,-14),P(16,-31));
                    m.Plate(paint.Primary,10.26f,2,P(25,-4),P(31,1),P(29,-13),P(18,-27.6f));
                    m.Plate(paint.Secondary,10.54f,1,P(26,-6),P(30,-2),P(28,-12),P(19.6f,-24.3f));
                    m.Jewel(accent,10.5f,P(28.6f,-6),P(20.1f,-23.5f),3.58f,1.23f);
                    m.Disc(Alloy,10.89f,P(28.4f,-5.1f),1.63f,1,ArmorDetails.Mark.Bolt);
                    m.Bar(Iron,6,P(17,4),P(27,9),6,6);
                    m.Bar(enamel,7,P(27,9),P(25,-7),6,7);
                    m.Bar(Alloy,8,P(25,-7),P(17,-17),3,8);
                    m.Bar(enamel,7,P(26,-6),P(18,-16),3,7);
                    // The exposed pivots pass through both faces of the shears.
                    m.Hinge(P(27,8),9,4.2f,9);
                    m.Disc(accent,9.49f,P(27,8),1.74f,.86f,ArmorDetails.Mark.Lens);
                    break;
                case 2: // Stacked spore reservoirs and supply lines.
                    for (int j=0;j<2;j++)
                    {
                        var elbow = P(19+j*12,-20+j*5);
                        var tip = P(24+j*3,-31+j*7);
                        m.Bar(Iron,3,P(22,-6),elbow,4,4);
                        var n = (tip-elbow).Normalized().Orthogonal();
                        m.Plate(paint.Primary,3,4,elbow+n*1.3f,tip+n*2.4f,tip-n*2.4f,elbow-n*1.3f);
                        m.Strip(accent,3.18f,elbow,tip,.68f);
                        m.Hinge(elbow,3.3f,2.38f);
                        var hook = tip+P(j==0 ? 3 : -3,-5);
                        m.Plate(paint.Trim,3.25f,4,tip+P(-2.26f,1.2f),tip+P(2.26f,1.2f),hook);
                        m.Disc(Carbon,3.78f,tip,2.48f,4);
                        m.Disc(accent,4.14f,tip,1.72f,1,ArmorDetails.Mark.Lens);
                    }
                    // The top reservoir must clear the near cover even with
                    // the arms tucked in during the entrance.
                    var previous = Vector2.Zero;
                    for (int j=0;j<3;j++)
                    {
                        var p = j switch { 0=>P(26.5f,12), 1=>P(29,1.5f), _=>P(22,-8) };
                        if (j>0) m.Bar(Brass,6.45f,previous,p,1.4f);
                        m.Disc(Carbon,6,p,6,6);
                        m.Disc(Brass,7,p,4.7f,3,ArmorDetails.Mark.Bezel);
                        m.Disc(Carbon,8.8f,p,3.3f,2);
                        m.Disc(accent,9.2f,p,2.61f,1,ArmorDetails.Mark.Lens);
                        previous = p;
                    }
                    m.Bar(Alloy,6.45f,P(24,12),P(13,7),1.4f);
                    break;
                case 3: // Outboard furnace vents.
                    m.Bar(Carbon,6,P(20,-5),P(25,11),10,6);
                    for (int j=0;j<4;j++)
                    {
                        m.Bar(Iron,7,P(18+j,-6+j*5),P(30+j,-4+j*5),4,7);
                        m.Bar(Carbon,7.24f,P(20+j,-5.66f+j*5),P(28+j,-4.33f+j*5),2.34f,.8f);
                        m.Strip(new("ff842d"),7.48f,P(21+j,-5.5f+j*5),P(27+j,-4.5f+j*5),1.02f);
                        m.Disc(Carbon,8.5f,P(30+j,-4+j*5),1.9f,8.5f);
                        m.Disc(Gold,8.8f,P(30+j,-4+j*5),1.42f,1,ArmorDetails.Mark.Lens);
                    }
                    break;
                case 4: // Two broken arcs of violet glass in a brass track.
                    for (int j=-2;j<=2;j++)
                    {
                        var a = Vector2.FromAngle(j*.32f);
                        var p = P(a.X*28,a.Y*28);
                        var t = P(-a.Y*4.9f,a.X*4.9f);
                        var axis = P(a.X,a.Y);
                        m.Plate(paint.Secondary,3.5f,4,p-t-axis*2.26f,p-t+axis*2.12f,
                            p+t+axis*2.12f,p+t-axis*2.26f);
                        m.Bar(Brass,3.78f,p-axis*1.45f-t*.9f,p-axis*1.45f+t*.9f,.8f);
                        if (j%2==0)
                        {
                            m.Plate(paint.Primary,4.1f,3,p-t*.88f,p+axis*5.2f,p+t*.88f,p-axis*4);
                            m.Disc(Iron,4.35f,p,3.2f,1,ArmorDetails.Mark.Bezel);
                            m.Disc(accent,4.52f,p,2.2f,1,ArmorDetails.Mark.Lens);
                        }
                        else m.Strip(accent,4,p-t*.72f,p+t*.72f,1.25f);
                    }
                    break;
                case 5:
                    m.Plate(paint.Primary,3,4,P(18,8),P(39,24),P(33,2),P(21,-5));
                    for (int j=0;j<3;j++)
                    {
                        float x = 23+j*6;
                        float z = 5-.34f*j;
                        var tip = P(x+7,-17+j*5);
                        var high = P(x+2.6f,11+j*4);
                        var low = P(x,-8+j*5);
                        m.Plate(Iron,z-1,5,P(x-4,4+j*4),high,tip,low);
                        m.TrimmedPlate(j==1 ? paint.Trim : Brass,Alloy,z,2,P(x-4,4+j*4),high,tip,low);
                        m.Plate(paint.Secondary,z+.28f,1,P(x-2,4+j*4),high-P(.58f,3),tip+P(-1,4),low+P(1.2f,1.7f));
                        m.Jewel(paint.Trim,z+.25f,P(x,4+j*4),tip+P(-1,4),3.1f,1.22f);
                    }
                    m.Bar(Carbon,6,P(14,2),P(31,8),8,6);
                    for (int j=0;j<3;j++)
                    {
                        m.Bar(enamel,7,P(18+j*5,1+j*2),P(20+j*5,13+j*3),4,7);
                        var p = P(20+j*5,12+j*3);
                        m.Disc(Carbon,8.4f,p,2.55f,2);
                        m.Disc(Brass,8.7f,p,1.93f,1,ArmorDetails.Mark.Bolt);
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
                m.Bar(Carbon,6.24f,new(s*13.8f,7.7f),new(s*18.5f,11.96f),1.17f,.8f);
                m.Bar(colors?.Trim ?? Alloy,6.36f,new(s*15.62f,9.33f),new(s*18.3f,11.76f),.53f,.4f);
            }
        }
        m.Grille(colors?.Trim ?? Iron,10.2f,4,new(0,-4.5f),12,3.6f);
        Fit(root,m.Bake());
    }

    private static void DressMobPart(MeshInstance3D part,MobBody body,MobShape shape,MobCoat coat,FinishMap material)
    {
        if (coat is MobCoat.Optic or MobCoat.Thruster) return;
        var span = part.Scale;
        // Turn the lower fin over about its long axis. Its leading edge
        // and the eyespot now match the upper one, with no negative scale.
        if (shape is MobShape.MothWing or MobShape.RayFin && part.Position.Y<0)
            part.RotateObjectLocal(Vector3.Up,Mathf.Pi);
        switch (shape)
        {
            case MobShape.MothWing: part.PrintPanel(PanelPrint.Eyespot); break;
            case MobShape.RayFin: part.PrintPanel(PanelPrint.RayFin); break;
            case MobShape.Petal when span.Y>10: part.PrintPanel(PanelPrint.Petal); break;
            case MobShape.Bell: part.PrintPanel(PanelPrint.Bell,PanelPrint.Bell); break;
            case MobShape.Cap: part.PrintPanel(PanelPrint.Gills,PanelPrint.Gills); break;
            case MobShape.Dome when body==MobBody.Beetle:
                part.PrintPanel(PanelPrint.Carapace,PanelPrint.Carapace,PanelPrint.Shell);
                break;
            case MobShape.Orb when body==MobBody.Crab && coat==MobCoat.Primary:
                part.PrintPanel(PanelPrint.Carapace,top:PanelPrint.Shell);
                break;
            case MobShape.Helmet: part.PrintPanel(PanelPrint.Fairing,PanelPrint.Vent,PanelPrint.Crown); break;
            case MobShape.Jacket: part.PrintPanel(PanelPrint.Sleeve,PanelPrint.Sleeve,PanelPrint.Bolt); break;
            case MobShape.Muzzle: part.PrintPanel(PanelPrint.Vent,PanelPrint.Vent); break;
            case MobShape.Cylinder when body==MobBody.Sentry && coat==MobCoat.Primary:
                if (part.Position.Y<0) part.RotateObjectLocal(Vector3.Right,Mathf.Pi);
                part.PrintPanel(PanelPrint.Fairing,PanelPrint.Vent,PanelPrint.Turbine);
                break;
            case MobShape.Cowl when coat==MobCoat.Seal:
                part.PrintPanel(end:PanelPrint.Socket,top:PanelPrint.Fairing);
                break;
            case MobShape.Cowl when body==MobBody.Carrier && coat==MobCoat.Trim:
                part.PrintPanel(PanelPrint.Fairing,PanelPrint.Vent,PanelPrint.Turbine);
                break;
            case MobShape.Bracer: part.PrintPanel(PanelPrint.Pod,PanelPrint.Fairing,PanelPrint.Vent); break;
            case MobShape.Block when body==MobBody.Tread && coat==MobCoat.Trim:
                part.PrintPanel(PanelPrint.Pod,PanelPrint.Raider);
                break;
            default:
                if (coat==MobCoat.Seal && span.Z>16)
                    part.PrintPanel(end:PanelPrint.Vent,top:PanelPrint.Fairing);
                else if (material==FinishMap.Armor && span.X>=20)
                    part.PrintPanel(PanelPrint.Fairing,PanelPrint.Vent,PanelPrint.Engine);
                break;
        }
    }

    // Vertex paint is baked into each rigid assembly. Keep two liveries of
    // the same unit independent, while members of one pack reuse the mesh.
    private readonly Dictionary<(MobSpecies,RobotPaint),Dictionary<MobJoint,ArrayMesh>> _mobArmor = new();

    private void FitMob(MobShell shell, MobSpecies species,RobotPaint colors)
    {
        if (!_mobArmor.TryGetValue((species,colors),out var meshes))
            _mobArmor[(species,colors)] = meshes = BuildArmor(species,colors);
        foreach (var (joint,mesh) in meshes)
        {
            var part = Fit(shell.Joint(joint),mesh);
            part.Name = "Fittings";
            if (joint==MobJoint.Frame && species.Body==MobBody.Tread) shell.FitTrack(part);
        }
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
        var bright = colors.Accent.Lerp(colors.Primary,.56f).Darkened(.13f);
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
            // The sleeve runs through the hull. Leave a dark gap between
            // the retaining rings when the patrol turns end-on.
            var hub = new Vector2(6,2);
            m.Disc(Seal,10.6f,hub,5,11);
            m.Disc(Iron,7.44f,hub,5.28f,2.7f);
            m.Disc(relic ? Brass : trim,6.96f,hub,5.43f,1.13f);
            m.Bar(dark,4.8f,new(10.63f,.06f),new(10.63f,3.94f),1.22f,5);
            m.Bar(relic ? Brass : trim,3.06f,new(11.07f,2),new(11.48f,2),.94f,4);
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
            if (species.Body==MobBody.Carrier)
            {
                m.Grille(Iron,10.89f,1,new(-3.29f,1.46f),7.27f,4.4f);
                m.Bar(trim,11.25f,new(-7.8f,4.18f),new(.65f,4.18f),.66f);
                m.Bar(Iron,11.25f,new(-6.28f,-1.47f),new(1.96f,-1.47f),.84f);
                for (int i=0;i<6;i++)
                {
                    var axis = Vector2.FromAngle(i*Mathf.Tau/6);
                    m.Bar(Carbon,11.57f,new Vector2(7,2)+axis*3.7f,new Vector2(7,2)+axis*4.81f,.62f);
                }
            }
        }
        else if (housing==SensorHousing.Hunter)
        {
            // Low brow and an undercut jaw. The tooth projects below the
            // eye without covering the illuminated strip at full pitch.
            m.Plate(Seal,11,4,new(-8,3),new(-2,6),new(11,4),new(10,0),new(6,-3),new(-5,-2));
            m.Panel(dark,11.53f,2,marking,new(-2.8f,1.35f),new(3.8f,2.6f),
                new(-10,3),new(-6,5),new(1,5),new(3,-1),new(-3,-3),new(-9,-1));
            m.Plate(paint,12.14f,2,new(-5,6),new(1,7),new(12,4),new(10,3.45f),new(1,4.5f));
            m.Disc(Iron,12.32f,new(1,5.68f),.85f,1,ArmorDetails.Mark.Bolt);
            m.Plate(trim,11.9f,2,new(4,-.49f),new(10,.25f),new(8,-3),new(5,-3.3f));
            if (species.Body==MobBody.Beast)
                m.Plate(bright,12.3f,2,new(8,-.86f),new(11,0),new(9,-5));
        }
        else if (housing==SensorHousing.Flight)
        {
            m.Plate(Seal,11.12f,4,new(-9,1),new(-1,5),new(11,4),new(11,.2f),new(2,-2));
            m.Panel(paint,11.6f,3,ArmorDetails.Mark.Intake,new(-1.76f,1.47f),new(3.35f,1.8f),
                new(-9,1),new(-1,5),new(4,4),new(2,-2),new(-4,-1));
            m.Plate(dark,11.72f,2,new(-8,2.6f),new(-2,6),new(7,5.8f),new(11,4),new(1,4.26f));
            m.Bar(trim,11.9f,new(-1,5.27f),new(6.7f,5),.68f,.7f);
            m.Plate(trim,11.47f,2,new(2,-.65f),new(10,.18f),new(7,-1.64f),new(2,-2.2f));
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
            m.TrimmedPlate(dark,Alloy,6,3,new(9,3.5f),new(13,3.5f),new(20,2),new(20,0),new(11,-1.5f));
            m.Bar(Brass,6.22f,new(12,1),new(19,1),.83f,.65f);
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
                    m.TrimmedPlate(Brass,Iron,11,5,new(-9,1),new(-3,7),new(2,1),new(-3,-5));
                    m.Plate(dark,11.28f,1,new(-7.7f,1),new(-3,5.8f),new(1,1),new(-3,-3.8f));
                    m.Jewel(bright,11.23f,new(-3.2f,-2.2f),new(-3.2f,4.2f),5.6f,1.09f);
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
                    m.Bar(Iron,3.5f,elbow,pipe,3,4);
                    m.Bar(Brass,3.85f,pipe+new Vector2(-1.6f,-.6f),pipe+new Vector2(1.6f,.6f),1.25f,5);
                    m.Bar(Carbon,3.64f,elbow.Lerp(pipe,.57f),elbow.Lerp(pipe,.84f),1.31f);
                }
                m.Bar(Seal,10,new(-11,-7),new(7,-7),7.6f,4);
                // Paired shoes, indexed in UV2.y. Hardware wraps them around
                // the axles, so the wheel hubs and exposed tread turn together.
                float halfLink = MobShell.LinkPitch*.445f;
                for (int j=0;j<18;j++)
                {
                    m.SetSurfaceData(new(0,-1-j));
                    m.Bar(Iron,10.42f,new(-halfLink,0),new(halfLink,0),1.28f,5);
                    m.Bar(Carbon,10.61f,new(-.84f,.37f),new(.84f,.37f),1,4.65f);
                }
                m.SetSurfaceData(default);
                for (int j=-1;j<=1;j++)
                {
                    var wheel = Mount(MobShapes.Wheel(j));
                    var axle = MobShapes.Axle(j);
                    wheel.Disc(Iron,10.3f,axle,3.84f,2,ArmorDetails.Mark.Bezel);
                    wheel.Disc(Carbon,10.55f,axle,3.22f);
                    for (int k=0;k<3;k++)
                    {
                        var dir = Vector2.FromAngle(k*Mathf.Tau/3+j*.72f);
                        wheel.Bar(k==0 ? Brass : trim,10.83f,axle+.65f*dir,axle+3.5f*dir,1.25f);
                    }
                    wheel.Disc(Alloy,11,axle,1.49f,1,ArmorDetails.Mark.Bolt);
                    wheel.Disc(Seal,11.3f,axle,.8f);
                }
                m.TrimmedPlate(paint,Alloy,10.74f,4,new(-15,-2.8f),new(-13,.5f),
                    new(-6,.5f),new(-3,-1),new(-3,-2.8f));
                m.Bar(trim,10.92f,new(-13,-1.25f),new(-8,-1.25f),.85f);
                m = Mount(MobJoint.Shield);
                m.TrimmedPlate(dark,Brass,9,3,new(10.2f,7),new(13,8),new(17.3f,-8.2f),
                    new(14.2f,-10.16f),new(12,-6));
                m.Bar(Carbon,9.18f,new(11.55f,5.67f),new(14.72f,-7.03f),1.21f,.7f);
                for (int j=0;j<3;j++)
                    m.Bar(trim,9.36f,new(11.3f+j,3.8f-4*j),new(13.47f+j,3.26f-4*j),.83f,.55f);
                if (species.Attack == MobAttack.Ram)
                    for (int j=0;j<3;j++)
                    {
                        Vector2 P(float x,float y) => new(x+j*1.3f,y-j*5);
                        // Two replaceable teeth sit proud of a shorter steel web.
                        m.Plate(Iron,7,9,P(13.1f,6),P(17.8f,5),P(15,1.7f));
                        m.TrimmedPlate(trim,Brass,7.3f,5.2f,P(13.6f,6.26f),P(19.5f,5),P(16.8f,3.8f),P(14,4.25f));
                        m.Bar(Brass,7.56f,P(14.4f,5.4f),P(16.59f,5.04f),.57f,.6f);
                    }
                else m.Hinge(new(13,-1),11,2.45f);
                break;
            case MobBody.Cannon:
            case MobBody.SiegeWalker:
                m = Mount(MobJoint.Barrel);
                bool siege = species.Body==MobBody.SiegeWalker;
                // The walker brace swings past the heavy armor at Z = ±10.
                float z = siege ? 10.3f : 7;
                var rise = siege ? new Vector2(0,4) : Vector2.Zero;
                var breech = new Vector2(9,15)+rise;
                m.Bar(Carbon,z,new(1,6),breech,4.7f,4);
                m.Bar(Alloy,z+.22f,new(1,7),breech,1.5f);
                m.TrimmedPlate(Iron,Brass,z+.5f,3,new Vector2(5,16.2f)+rise,new Vector2(5.5f,18)+rise,
                    new Vector2(7.1f,18)+rise,new Vector2(13.6f,13.4f)+rise,new Vector2(14,12)+rise,
                    new Vector2(12.6f,10.3f)+rise,new Vector2(6,14.6f)+rise);
                m.Bar(Brass,z+.68f,breech+new Vector2(-2.56f,1.6f),breech+new Vector2(3.38f,-2.76f),1.22f);
                m.Disc(Iron,z+.91f,breech,1.34f,1,ArmorDetails.Mark.Bolt);
                m.Hinge(new(1,7),z+1,3.3f);
                if (!siege)
                {
                    // Stowed stabilizer and a hinged feed hopper behind the breech.
                    m = Mount(MobJoint.Frame);
                    m.Plate(dark,6,8,new(-19,6.4f),new(-18,9),new(-10,8),new(-7,0),
                        new(-13,-2),new(-15,-1),new(-17.5f,3.5f));
                    m.Bar(Iron,6.25f,new(-18.1f,8.6f),new(-10.1f,7.6f),1.05f,9);
                    m.Bar(trim,6.32f,new(-18.1f,8.83f),new(-10.1f,7.83f),1.05f,3);
                    m.Bar(Brass,2.2f,new(-14.5f,8.46f),new(-13.4f,8.34f),1.08f,3);
                    m.Bar(Iron,6.32f,new(-18.2f,6.42f),new(-11.1f,5.58f),2.84f,1);
                    m.Bar(Brass,6.48f,new(-17.3f,6.32f),new(-12.74f,5.75f),1.04f,.55f);
                    m.Hinge(new(-14,2),6.4f,2.2f);
                    m.Plate(paint,3,5,new(-10,-2),new(-8.5f,-5),new(-16.3f,-11.9f),
                        new(-18.5f,-11.9f),new(-19,-10.4f),new(-17.5f,-8.4f));
                    m.Bar(Carbon,3.4f,new(-18.7f,-11.4f),new(-15.84f,-11.4f),1.5f,7);
                    m.TrimmedPlate(dark,Alloy,9,3,new(-13,-10),new(-12,-5),new(12,-5),new(13,-10));
                    for (int j=-3;j<=3;j++)
                    {
                        float x = j*3.55f;
                        m.Bar(Carbon,8.24f,new(x-.34f,-11.25f),new(x+.28f,-9.97f),2.4f,9);
                    }
                    for (int j=-1;j<=1;j++) m.Hinge(new(j*9,-8),9.5f,2.65f);
                    for (int j=-1;j<=1;j+=2) m.Grille(paint,9.36f,1,new(j*4.5f,-7.6f),4,3.1f);
                }
                else for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    m.Bar(paint,4,new(s*10,0),new(s*18,-5),5,6);
                    m.Bar(Carbon,3.6f,new(s*18,-5),new(s*16,-10),4,4);
                    m.Hinge(new(s*18,-5),5,2.9f);
                    m.Bar(Iron,8.3f,new(s*10,-5),new(s*12,-10),2,2);
                    m.Hinge(new(s*10,-5),8,3.4f);
                    m.TrimmedPlate(dark,Brass,9.24f,3,new(8*s,-9),new(12*s,-7),new(17*s,-8),
                        new(18*s,-11.52f),new(7*s,-11.52f));
                    m.Bar(trim,9.49f,new(s*11,-10),new(s*16,-10),1.08f);
                }
                if (siege)
                {
                    m = Mount(MobJoint.Frame);
                    m.TrimmedPlate(dark,Brass,10.55f,5,new(-15.8f,10),new(-13,14),new(-5,13),
                        new(-2,9),new(-4,5),new(-13,5));
                    m.Grille(paint,10.84f,1,new(-9.5f,9.5f),9.1f,5.21f);
                    m.Bar(trim,10.9f,new(-12,6.3f),new(-6,6.3f),.75f);
                }
                break;
            case MobBody.Sentry:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    Vector2 P(float x,float y) => new(x,s*y);
                    m.TrimmedPlate(paint,Brass,5,3,P(8,6),P(9,10),P(17,15),P(19,12),P(14,7));
                    m.Bar(dark,4.4f,P(16,12),P(20,16),2.6f);
                    m.Bar(Brass,4.6f,P(18.3f,14.3f),P(21,17),1.55f,3);
                    m.Bar(Iron,7,P(-12,7),P(11,7),3,6);
                    m.Grille(dark,8.85f,4,new(0,s*8),14,3.8f);
                    m.Disc(Carbon,5.24f,P(16,12),2.23f);
                    m.Disc(bright,5.5f,P(16,12),1.38f,1,ArmorDetails.Mark.Lens);
                    if (species.Attack==MobAttack.Pulse)
                    {
                        for (int j=-2;j<=2;j++)
                            m.Bar(Brass,4,new(j*3,s*9),new(j*3,s*(12.5f-j*j*.41f)),1.75f,5);
                    }
                    else
                    {
                        var tip = new Vector2(-16,s*13);
                        m.Bar(Iron,3.5f,P(-9,9),tip,3.66f,4);
                        m.Disc(Brass,4,tip,2.14f,4,ArmorDetails.Mark.Bolt);
                        m.Plate(dark,3,4,P(-10,10),P(-16,12),P(-20,11),P(-19,8),P(-13,7));
                        m.Bar(trim,3.4f,P(-18,10),P(-14,9),1.2f);
                    }
                }
                break;
            case MobBody.Carrier:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    var hub = new Vector2(s*15,4);
                    m.Bar(dark,4,hub,new(s*24,11),5,6);
                    Vector2 P(float x,float y) => new(s*x,y);
                    m.Plate(dark,5,6,P(18,9),P(23,16),P(29,17),P(26,11),P(24,8));
                    m.Plate(paint,5.32f,1,P(21,11),P(24,15.28f),P(28.1f,16.2f),P(25.2f,11));
                    m.Bar(trim,5.58f,P(23.22f,13.6f),P(27.4f,14.52f),.82f);
                    m.Bar(Carbon,8.2f,P(19.4f,1.4f),P(24,9),3.7f,8.7f);
                    m.Bar(Iron,8.52f,P(20.61f,1.23f),P(25.23f,9.18f),1.33f);
                    m.Bar(paint,8.7f,P(21.24f,3.66f),P(24.3f,9.45f),1.54f);
                    m.Bar(Iron,10.15f,P(12,8.9f),P(23,10.22f),1.79f,4);
                    m.Bar(Brass,10.42f,P(16,9.4f),P(22,10.12f),.7f);
                    m.Disc(Seal,10,hub,5.6f,3);
                    m.Disc(Iron,10.25f,hub,5.37f,1,ArmorDetails.Mark.Bezel);
                    m.Disc(Seal,10.45f,hub,4.6f);
                    var fan = Mount(s<0 ? MobJoint.PortFan : MobJoint.StarboardFan);
                    for (int i=0;i<9;i++)
                    {
                        var axis = Vector2.FromAngle(i*Mathf.Tau/9);
                        var vane = axis.Rotated(.44f*s);
                        var edge = vane.Orthogonal()*s;
                        fan.Plate(i==0 ? Brass : Iron,10.86f,.52f,hub+axis-edge*.21f,hub+vane*4.21f-edge*.81f,
                            hub+vane*4.39f,hub+vane*3.8f+edge*.64f,hub+axis+edge*.35f);
                        fan.Bar(Alloy,10.94f,hub+axis*1.56f,hub+vane*4.16f-edge*.37f,.24f,.32f);
                    }
                    fan.Disc(Carbon,11.21f,hub,1.47f);
                    fan.Disc(Alloy,11.45f,hub,1.08f,1,ArmorDetails.Mark.Bolt);
                }
                m = Mount(MobJoint.Frame);
                // The low bridge spans both sides of the drop bay. Its two
                // forward panes stay dark enough to pick out the targeting lens.
                m.TrimmedPlate(dark,Alloy,9.61f,4,new(-11,6.83f),new(-7,13.1f),new(7,13.1f),new(11,6.83f));
                m.Bar(Iron,9.84f,new(-8,12.91f),new(8,12.91f),.9f,10);
                m.Bar(paint,7.9f,new(-6.1f,13.76f),new(5.7f,13.76f),1.07f,8);
                m.Bar(Carbon,5.72f,new(-4,14.56f),new(3,14.56f),.78f,6);
                m.Bar(Alloy,1.44f,new(-4,14),new(-5.59f,17.58f),.69f,2);
                m.Bar(Iron,1.66f,new(-7.15f,17.47f),new(-3.18f,17.47f),.84f,2);
                for (int s=-1;s<=1;s+=2)
                {
                    m.Panel(new("294561"),9.87f,1,ArmorDetails.Mark.Glass,new(0,10.1f),new(8,1.51f),
                        new(s*.4f,8.4f),new(s*.4f,11.82f),new(s*6.3f,11.82f),new(s*8.41f,8.4f));
                    m.Bar(Carbon,10.08f,new(s*4.32f,8.42f),new(s*3.18f,11.91f),.53f);
                    m.Strip(bright,10.12f,new(s*4.6f,8.81f),new(s*7.9f,8.81f),.48f);
                    m.Bar(Iron,8.98f,new(s*9,-.98f),new(s*14,-4.67f),1.12f,6);
                    m.Plate(dark,9.46f,5,new(s*8,-2),new(s*13.12f,-4.44f),new(s*11,-6.6f),new(s*5,-6.6f));
                    m.Bar(trim,9.63f,new(s*7.15f,-5.84f),new(s*11.51f,-5.84f),.53f);
                }
                m.Grille(Iron,9.14f,1.7f,new(0,-4.81f),10.61f,3.68f);
                m.Bar(Iron,8,new(-9,-7),new(9,-7),2.8f,6);
                for (int j=-1;j<=1;j++)
                {
                    float x = j*6;
                    m.Bar(dark,6,new(x,-6),new(x,-11.5f),4.6f,4);
                    m.Bar(Brass,6.29f,new(x-2.3f,-10.8f),new(x+2.3f,-10.8f),1.04f);
                    m.Disc(Alloy,8.27f,new(x,-7),1.14f,1,ArmorDetails.Mark.Bolt);
                }
                break;
            case MobBody.Rotor:
                m = Mount(MobJoint.Rotor);
                for (int j=0;j<3;j++)
                {
                    var axis = Vector2.FromAngle(Mathf.Pi/2-j*Mathf.Tau/3);
                    var tangent = axis.Orthogonal();
                    m.TrimmedPlate(dark,Alloy,5,3,axis*4-tangent*4,axis*16-tangent*1.8f,
                        axis*16+tangent*1.8f,axis*6+tangent*2);
                    m.Bar(Brass,5.24f,axis*7,axis*13,1);
                    m.Hinge(axis*15,6,2.7f);
                    m.Plate(paint,3.5f,4,axis*16-tangent*3,axis*21-tangent,axis*23+tangent*5,
                        axis*21+tangent*12,axis*17+tangent*5);
                    m.Plate(trim,3.71f,.7f,axis*20-tangent*.46f,axis*22.84f+tangent*5,
                        axis*21+tangent*11.75f,axis*20.36f+tangent*5);
                    m.Bar(dark,3.72f,axis*18,axis*19.9f+tangent*6,1.34f,.83f);
                }
                break;
            case MobBody.Wing:
            case MobBody.Ray:
            case MobBody.Moth:
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    Vector2 P(float x,float y) => new(x,s*y);
                    m.Bar(dark,5.7f,P(-2,3),P(-9,7.5f),3.7f,5);
                    m.Hinge(P(-8,7),6.36f,2.26f);
                    if (species.Body==MobBody.Moth)
                    {
                        // A fine spar below the printed eyespot carries the hinge.
                        m.Bar(Brass,5.85f,P(-8,7),P(-13,7.82f),1.24f,4.8f);
                        var antenna = Mount(MobJoint.Frame);
                        antenna.Bar(dark,1,P(7,4),P(14,10),1.35f);
                        antenna.Bar(trim,1,P(14,10),P(19,12),1.1f);
                        antenna.Disc(dark,1.7f,P(19,12),1.88f,2);
                        antenna.Disc(bright,1.94f,P(19,12),1.42f,1,ArmorDetails.Mark.Lens);
                    }
                    else if (species.Body==MobBody.Ray)
                    {
                        m.Plate(dark,3,3,P(-10,8),P(-14,11.7f),P(-22,16.8f),P(-20,13.3f),P(-16,10));
                        m.Bar(trim,3.18f,P(-14,10.9f),P(-20.4f,15.08f),.72f,.62f);
                        var rudder = Mount(MobJoint.Frame);
                        rudder.Plate(paint,1.4f,2,P(-18,1),P(-25,4.5f),P(-27,1.3f),P(-22,-.15f));
                    }
                    else
                    {
                        m.TrimmedPlate(paint,Alloy,5.3f,3,P(-3,5),P(-6,11),P(-21,19),P(-18,12),P(-11,6));
                        m.Plate(trim,5.56f,.8f,P(-8,10.8f),P(-19.7f,17.68f),P(-15.7f,13.5f));
                        m.Plate(dark,4.2f,5,P(-10,6),P(-16,11),P(-23,10),P(-18,7));
                        m.Bar(Brass,4.5f,P(-15,8.8f),P(-20.5f,9.5f),.83f);
                        m.Disc(Carbon,5.67f,P(-17,12),2.46f,2);
                        m.Disc(bright,5.95f,P(-17,12),1.57f,1,ArmorDetails.Mark.Lens);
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
                        Vector2 P(float x,float y) => new(j*x,y);
                        m.TrimmedPlate(paint,trim,4.7f,3,P(10,-2),P(18,-4),P(20,-7),P(16,-8),P(10,-6));
                        m.TrimmedPlate(trim,Iron,4.2f,3.7f,P(16,-6),P(20,-6),P(22,-12),P(19,-11));
                        m.Disc(Iron,5,P(17.5f,-6),1.47f,1,ArmorDetails.Mark.Bolt);
                        m = Mount(MobJoint.Frame);
                        m.Hinge(P(15,3),7.4f,3.6f);
                        // The inner tooth stays on the palm. Only the hooked
                        // outer finger opens when the attack winds up.
                        m.Plate(trim,3.9f,4,P(12,6),P(9,10),P(12.6f,15),P(12.4f,11),P(15,7));
                        m = Mount(j<0 ? MobJoint.LeftClaw : MobJoint.RightClaw);
                        m.TrimmedPlate(dark,Brass,5.8f,3,P(14,3),P(19,14),P(22,13),P(21,8),P(17,2));
                        m.Plate(paint,4.6f,5,P(16,11),P(16.5f,17),P(20,18),P(22,15),P(20,9));
                        m.TrimmedPlate(trim,paint,4.88f,4.6f,P(12.4f,15.6f),P(20,19),P(20,15.4f),P(16.7f,14.3f));
                        m.Bar(dark,5.1f,P(16.8f,16.3f),P(19,17.2f),.76f);
                        m.Jewel(bright,5.76f,P(16.78f,5.8f),P(19.9f,12.1f),1.78f,.72f);
                    }
                    else
                    {
                        m.TrimmedPlate(dark,Alloy,8.85f,2,new(x-1.96f,-5),new(x+1.52f,-4.7f),
                            new(x+2.1f,-9.8f),new(x-1.51f,-9.8f));
                        m.Plate(Iron,9,2,new(x-2,-9.55f),new(x-1.48f,-8.83f),new(x+1.46f,-8.83f),
                            new(x+2.94f,-9.49f),new(x+3.17f,-10.28f),new(x+2.6f,-11),new(x-1.61f,-11));
                        m.Bar(trim,9.23f,new(x-.8f,-9.7f),new(x+1.32f,-9.7f),.55f,.6f);
                    }
                }
                if (species.Body==MobBody.Beetle)
                {
                    m = Mount(MobJoint.Frame);
                    // Raised spine between the two spotted wing cases.
                    m.TrimmedPlate(dark,Brass,3.6f,3,new(-15,10),new(-12,15),new(-6,17),
                        new(0,16),new(5,12),new(-4,10.8f));
                    m.Jewel(bright,3.57f,new(-12.7f,13.8f),new(1.5f,14.6f),3,1.08f);
                    m.Bar(Brass,7,new(-13,5),new(-16,1),1.65f,4);
                    m.Plate(paint,4,3,new(12.5f,9.4f),new(17,14.9f),new(20.22f,16.55f),
                        new(20.82f,16.21f),new(20.4f,14.1f),new(16.4f,8.5f),new(14,7.7f));
                    m.Plate(trim,4.18f,.61f,new(15.7f,12.39f),new(17.4f,14.52f),
                        new(19.83f,15.84f),new(18.02f,13.76f));
                    m.Disc(Iron,4.23f,new(15.08f,9.72f),1.13f,1,ArmorDetails.Mark.Bolt);
                    for (int s=-1;s<=1;s+=2)
                    {
                        m.Bar(Iron,4,new(4,8),new(8+s*3,15),1.3f,2);
                        m.Disc(trim,4.4f,new(8+s*3,15),1.36f,1,ArmorDetails.Mark.Bolt);
                    }
                }
                if (species.Body==MobBody.Beast)
                {
                    m = Mount(MobJoint.Frame);
                    m.TrimmedPlate(dark,Alloy,10,3,new(8,7),new(11.3f,8),new(13.2f,7.2f),new(15.5f,3.4f),
                        new(15.6f,1.2f),new(12,-2));
                    m.Plate(Iron,7,5,new(9,-2),new(16,-.2f),new(17,-1.5f),new(14,-3.5f),new(10,-3.8f));
                    m.Plate(trim,7.28f,2,new(11,-1.8f),new(14,-1.1f),new(12.6f,-5.42f));
                    m.TrimmedPlate(dark,Brass,6,5,new(-10,3),new(-13,7.4f),new(-18,6.1f),
                        new(-17,2.2f),new(-12,-1.2f));
                    m.Bar(Brass,6.2f,new(-15.2f,5.7f),new(-13.24f,1.82f),1.05f,.74f);
                    if (species.Attack==MobAttack.Pounce)
                    {
                        m.TrimmedPlate(dark,Brass,4,2,new(4,8),new(1.2f,15.7f),new(1.1f,19.46f),new(1.55f,19.68f),
                            new(3.6f,18.1f),new(6.7f,12.4f),new(7.4f,8));
                        m.Jewel(bright,3.95f,new(2.18f,17.67f),new(5.08f,12.19f),1.85f,.68f);
                        m.Disc(Iron,4.28f,new(5.12f,10.46f),1.07f,1,ArmorDetails.Mark.Bolt);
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
                m = Mount(MobJoint.Frame);
                m.TrimmedPlate(dark,Brass,7,4,new(6,6),new(8,11),new(13,8),new(16,3),new(14,-4),new(6,-3));
                m.Plate(trim,7.3f,3,new(11,-1),new(16,1),new(15,-3),new(11,-6));
                m.Jewel(bright,6.94f,new(8.4f,9.24f),new(13.8f,4.8f),2.29f,.76f);
                for (int j=1;j<=4;j++)
                {
                    m = Mount(MobShapes.SerpentJoint(j));
                    Vector2 p = MobShapes.SerpentSegment(j);
                    Vector2 prev = MobShapes.SerpentSegment(j-1);
                    m.Bar(Carbon,3,p,prev,5,6);
                    var dir = (prev-p).Normalized();
                    var across = dir.Orthogonal();
                    Vector2 Scute(float x,float y) => p+dir*x+across*y;
                    m.TrimmedPlate(dark,Alloy,7.05f-j*.3f,3,Scute(-5.6f,0),Scute(-.1f,4.7f),
                        Scute(4,3),Scute(4,-3),Scute(-.1f,-4.7f));
                    for (int s=-1;s<=1;s+=2)
                        m.Bar(trim,7.21f-j*.3f,Scute(-4.48f,0),Scute(-.22f,s*3.55f),.78f,.57f);
                    m.Hinge(p,7.3f,2.7f-j*.27f);
                    // Sweep each spine back with its own moving section.
                    float h = 10-j;
                    m.Plate(paint,1.65f,4,p+new Vector2(-2.64f,1),p+new Vector2(-4.58f,h),
                        p+new Vector2(-3.84f,h+.52f),p+new Vector2(-.7f,h-1.2f),p+new Vector2(1.73f,2));
                    m.Bar(trim,1.86f,p+new Vector2(-3.52f,h-.3f),p+new Vector2(-1.49f,h-1.45f),.68f,.66f);
                    if (j==4)
                    {
                        m.Plate(dark,2,3,p+new Vector2(2,2),new(-25,12),new(-27,6),new(-25,1),p+new Vector2(0,-2));
                        m.Jewel(bright,1.94f,new(-24.85f,1.7f),new(-25,10.6f),2.44f,.83f);
                    }
                }
                break;
            case MobBody.Crystal:
            case MobBody.Mask:
            case MobBody.Idol:
                RelicFrame(Mount(MobJoint.Frame),species.Body,paint,dark,bright);
                for (int s=-1;s<=1;s+=2)
                {
                    m = Side(s);
                    Vector2 P(float x,float y) => new(s*x,y);
                    bool idol = species.Body==MobBody.Idol;
                    float x = idol ? 15 : 10;
                    float y = species.Body==MobBody.Mask ? 15 : 7;
                    if (idol)
                    {
                        // Gilded feathers unfold with the stone instead of the eye.
                        m.Bar(Iron,2,P(5,1),P(x,1),3,3);
                        for (int i=0;i<2;i++)
                        {
                            var tip = P(22-i*2,12-i*13);
                            m.Plate(i==0 ? Brass : dark,4-i,4,P(13,3-i*6),tip,
                                P(21-i*2,5-i*10),P(16,-2-i*6),P(13,-3-i*5));
                            m.Bar(trim,4.19f-i,P(16,2-i*6),tip+P(-.74f,-2.6f),1.1f);
                        }
                    }
                    else if (species.Body==MobBody.Mask)
                    {
                        m.TrimmedPlate(dark,Brass,5.4f,3,P(10,-6),P(9,9),P(14,20),P(16,14),P(14,2));
                        m.Jewel(bright,5.37f,P(13,2),P(14.3f,17.5f),2.12f,.88f);
                    }
                    else
                    {
                        m.TrimmedPlate(paint,Brass,5.8f,3,P(6,-8),P(9,1),P(15,4),P(15,-3),P(11,-8));
                        m.Jewel(bright,5.74f,P(9.8f,-6.9f),P(14,1.94f),3.12f,1.23f);
                    }
                    m.Bar(dark,6,new(s*x,-3),new(s*(x+2),y),3,4);
                    m.Bar(Brass,6.18f,new(s*(x+.71f),.51f),new(s*(x+1.74f),y-1),.64f,.6f);
                    m.Hinge(new(s*x,-2),7,2.2f);
                    m.Disc(dark,7,new(s*(x+2),y),1.7f,2);
                    m.Disc(trim,7.2f,new(s*(x+2),y),1.1f,1,ArmorDetails.Mark.Bolt);
                }
                break;
            case MobBody.Fungus:
            case MobBody.Bloom:
                m = Mount(MobJoint.Frame);
                m.TrimmedPlate(dark,Brass,7.3f,5,new(-5.22f,-10),new(-3.5f,-4),new(3.5f,-4),
                    new(5.22f,-10),new(4,-11.7f),new(-4,-11.7f));
                m.Hinge(new(0,-6),7.56f,2.7f);
                m.Bar(Brass,7.66f,new(-2.63f,-10),new(2.63f,-10),.84f,.56f);
                if (species.Body==MobBody.Fungus) break;
                m = Mount(MobJoint.Crown);
                for (int j=-2;j<=2;j++)
                {
                    var axis = Vector2.FromAngle(Mathf.Pi/2-j*.71f);
                    var gem = new Vector2(0,2)+axis*12;
                    m.Disc(Brass,4.74f,gem,1.65f,2);
                    m.Disc(bright,5.03f,gem,1.36f,1,ArmorDetails.Mark.Lens);
                }
                break;
            case MobBody.Bell:
                var tail = Mount(MobJoint.Tail);
                m = Mount(MobJoint.TailTip);
                for (int j=-2;j<=2;j++)
                {
                    tail.Bar(Iron,3.5f,new(j*5,-1),new(j*5,-8),1.5f,3);
                    m.Disc(Brass,4,new(j*5,-8),1.54f,4,ArmorDetails.Mark.Bolt);
                    var tip = new Vector2(j*6,-16+Mathf.Abs(j)*1.6f);
                    m.Bar(paint,2,new(j*5,-8),tip,2.14f,3);
                    m.Disc(bright,2.4f,tip,1.11f);
                    var end = tip+new Vector2(j*2,-5+j*j*.63f);
                    var width = (end-tip).Normalized().Orthogonal()*1.73f;
                    m.Plate(dark,2.28f,3,tip,end+width,end+(end-tip).Normalized()*2,end-width);
                    m.Jewel(bright,2.24f,tip.Lerp(end,.25f),end+(end-tip).Normalized()*1.72f,2.48f,.92f);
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

    // Keep the central carving behind the sensor's full pitch and recoil.
    private static void RelicFrame(ArmorDetails m,MobBody body,Color paint,Color dark,Color light)
    {
        if (body==MobBody.Crystal)
        {
            m.TrimmedPlate(dark,Brass,6.75f,3,new(-7,-6),new(7,-6),new(7,-11),new(4,-13),new(-4,-13),new(-7,-11));
            m.Grille(paint,7,1,new(0,-10),9,4.5f);
            for (int s=-1;s<=1;s+=2)
                m.Plate(Brass,6.82f,3,new(7*s,-10),new(3*s,-5),new(6.9f*s,8));
            return;
        }
        bool mask = body==MobBody.Mask;
        float y = mask ? 11 : 10;
        float z = mask ? 8.5f : 9;
        m.Panel(dark,z,5,ArmorDetails.Mark.Sunstone,new(0,y),new(mask ? 10 : 7,6),
            new(-10,y),new(-5,y+4),new(0,y+6),new(5,y+4),new(10,y),new(7,y-5),new(-7,y-5));
        for (int s=-1;s<=1;s+=2)
        {
            Vector2 P(float x,float h) => new(s*x,h);
            if (mask)
            {
                m.Bar(Brass,z+.18f,P(2,7),P(9.7f,11.4f),1.05f,1);
                m.Plate(paint,7.25f,4,P(3,-5),P(9,-3),P(8,-10),P(5.2f,-13.5f));
                m.Jewel(light,7.21f,P(6.42f,-5.5f),P(5.48f,-11.9f),2.54f,.73f);
            }
            else
            {
                m.TrimmedPlate(Brass,Alloy,6,4,P(2,10),P(12,15.2f),P(9,7),P(4,5));
                m.Plate(dark,6.27f,2,P(4.5f,10),P(10.6f,13.65f),P(8.1f,8));
            }
        }
        if (mask) m.Grille(dark,7.9f,4,new(0,-8),8.8f,5);
        else
        {
            m.TrimmedPlate(dark,Brass,9,4,new(-8,-5),new(8,-5),new(0,-13.5f));
            m.Jewel(light,8.94f,new(0,-5.71f),new(0,-12.18f),5,.95f);
        }
    }
}
