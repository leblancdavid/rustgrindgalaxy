using Godot;
using static ArmorDetails;

public sealed partial class PlaceholderModels
{
    private static ArrayMesh DriveWheel(RobotPaint paint)
    {
        using var rotor = new ArmorDetails(paired:true);
        rotor.Disc(Seal,10,default,6.6f,10);
        rotor.Disc(Brass,10.3f,default,5.85f,2,ArmorDetails.Mark.Bezel);
        rotor.Disc(paint.Secondary.Lerp(Seal,.54f),10.52f,default,4.94f,1);
        for (int j=0;j<8;j++)
        {
            var axis = Vector2.FromAngle(Mathf.Tau*j/8);
            var flank = axis.Orthogonal();
            rotor.Plate(j%2==0 ? Alloy : Iron,10.9f,1,axis*2-flank,axis*5.5f-flank*.5f,
                axis*5.25f+flank*1.3f,axis*2+flank*.5f);
        }
        rotor.Disc(Iron,11.1f,default,3.2f,1,ArmorDetails.Mark.Bezel);
        rotor.Disc(Seal,11.28f,default,2.44f,.5f);
        rotor.Disc(paint.Accent,11.45f,default,1.97f,.5f,ArmorDetails.Mark.Lens);
        return rotor.Bake();
    }

    private void FitActuator(WardenRig root,int side,int sector,RobotPaint paint,ArrayMesh wheel)
    {
        int index = side<0 ? 0 : 1;
        var drive = root.Gears[index];
        drive.Position = new(side*13,6,0);
        Fit(drive,wheel);
        var cover = Plating(root,new(side*13.55f,6.6f,13.5f),new(15,15,4),paint.Primary,-side*.18f,
            FinishMap.Armor,sector switch { 0=>MobShape.Block, 1=>MobShape.Bracer, 2=>MobShape.Orb,
                3=>MobShape.Cowl, 4=>MobShape.Shoulder, _=>MobShape.Chest });
        cover.Name = side<0 ? "LeftCover" : "RightCover";
        root.Covers[index] = cover.PrintPanel(side<0 ? SurfaceMaps.GuardianSeal(sector) : PanelPrint.Drive);

        // Hinged extensions use the same local space as the gun arms. Keep
        // the warning lens and projectile line clear beneath the drive.
        var fin = root.Fins[index];
        switch (sector)
        {
            case 0:
                Plating(fin,new(29*side,15,0),new(13,17,18),paint.Primary,shape:MobShape.Cylinder)
                    .PrintPanel(PanelPrint.Vent);
                Plating(fin,new(29*side,23,0),new(14,4,19),Alloy,shape:MobShape.Cowl)
                    .PrintPanel(top:PanelPrint.Engine);
                break;
            case 1:
                fin.Position = new(side*26,7,0);
                Plating(fin,new(side*6,-14,0),new(8.6f,38,10),paint.Accent,Mathf.Pi+side*.38f,
                    FinishMap.Crystal,MobShape.Shard);
                break;
            case 2:
                fin.Position = new(side*27,4,0);
                for (int j=-1;j<=1;j++)
                    Plating(fin,new(side*(j==0 ? 6 : 1),j*10,0),new(14,18,11),j==0 ? paint.Accent : paint.Primary,
                        side*(j*.61f-1.5f),FinishMap.Spore,MobShape.Dome).PrintPanel(PanelPrint.Gills);
                break;
            case 3:
                fin.Position = new(side*22,0,0);
                Plating(fin,new(side*6,0,0),new(11,26,12),paint.Primary,-side*.26f,
                    FinishMap.Radiator,MobShape.Bracer);
                break;
            case 4:
                // Detached plates counter-rotate between the broken outer arcs.
                Plating(fin,new(side*22,0,0),new(6,17,9),paint.Trim,-side*.22f,
                    FinishMap.Prism,MobShape.Shard);
                break;
            case 5:
                fin.Position = new(side*21,3,0);
                using (var pinion = new ArmorDetails(paired:true))
                {
                    for (int k=0;k<3;k++)
                    {
                        var tip = new Vector2(side*(17-5.4f*k),14+5*k);
                        var normal = tip.Normalized().Orthogonal();
                        float z = 3.5f+.3f*k;
                        pinion.Plate(Seal,z-1,3.5f,normal*2,tip*.67f+normal*2.5f,tip*1.13f,tip*.67f-normal*2.5f,-normal*2);
                        pinion.TrimmedPlate(k==1 ? paint.Primary : paint.Trim,Brass,z,2,
                            normal*1.9f,tip*.67f+normal*2.35f,tip*1.12f,tip*.67f-normal*2.35f,-normal*1.9f);
                        pinion.Bar(Carbon,z+.22f,tip*.36f,tip*.89f,1.88f);
                        pinion.Jewel(paint.Accent,z+.2f,tip*.57f,tip*1.02f,1.8f,.85f);
                    }
                    Fit(fin,pinion.Bake());
                }
                break;
        }
    }

    private void FitMantle(WardenRig rig,int sector,RobotPaint paint)
    {
        var mount = rig.Mantle;
        using var m = new ArmorDetails(paired:true);
        switch (sector)
        {
            case 0: // Cast beam with pressure gauge, twin exhaust stacks.
                m.Bar(Carbon,7,new(-29,13),new(29,13),9,8);
                m.TrimmedPlate(paint.Primary,Brass,8,4,new(-28,11),new(-26,17.5f),new(26,17.5f),new(28,11));
                var meter = new Vector2(0,16);
                m.Disc(Seal,9,meter,7.7f,9);
                m.Disc(Alloy,9.74f,meter,7.15f,2,ArmorDetails.Mark.Bezel);
                m.Disc(Brass,10.15f,meter,6.34f,1.3f);
                m.Disc(Ice,10.52f,meter,5.94f,1,ArmorDetails.Mark.Dial);
                for (int s=-1;s<=1;s+=2)
                {
                    Vector2 P(float x,float y) => new(s*x,y);
                    m.Bar(Carbon,4,P(12,15),P(12,27),7,4);
                    m.Bar(Alloy,5,P(12,24),P(12,26),9,6);
                    m.Bar(Seal,3.46f,P(12,25),P(12,27.56f),6.3f,4);
                    m.Grille(Iron,4.28f,1,P(12,20.6f),5.4f,5);
                    m.Bar(Carbon,8.36f,P(8,14.6f),P(17,14.6f),2.9f);
                    m.Strip(paint.Accent,8.55f,P(8.6f,14.6f),P(13,14.6f),1.14f);
                    m.Disc(Brass,8.48f,P(19.6f,14.6f),1.62f,1,ArmorDetails.Mark.Bolt);
                    m.Bar(Brass,4.5f,P(15,20.6f),P(19.6f,20.6f),1.8f,4.5f);
                    m.Bar(Brass,4.51f,P(19,21.3f),P(19,16),1.83f,4.51f);
                    m.Bar(Alloy,5,P(16,19.1f),P(16,22),1.84f,5);
                }
                break;
            case 1: // Low ridge and two swept quartz horns.
                for (int s=-1;s<=1;s+=2)
                {
                    Vector2 P(float x,float y) => new(s*x,y);
                    m.Bar(Iron,6,P(4,4),P(18,14),7,7);
                    Plating(mount,new(s*18,17,0),new(11,36,11),paint.Accent,-s*.78f,
                        FinishMap.Crystal,MobShape.Shard);
                    Plating(mount,new(s*8,13,0),new(7,20,9),paint.Trim,-s*.41f,
                        FinishMap.Prism,MobShape.Shard);
                    m.TrimmedPlate(paint.Secondary,Alloy,6.7f,2,P(3,5),P(6,14),P(12,19),P(18,16),P(21,11),P(14,6));
                    m.Bar(Alloy,6.91f,P(12,19),P(20.8f,10.2f),1.35f);
                    m.Bar(Carbon,7.16f,P(11,15.6f),P(15.8f,10.8f),1.9f);
                    m.Strip(paint.Accent,7.33f,P(11,15.6f),P(15.8f,10.8f),.86f);
                }
                break;
            case 2: // A broad cap, with a shorter crop of budding vents.
                Plating(mount,new(0,15,0),new(49,25,18),paint.Primary,0,FinishMap.Spore,MobShape.Dome)
                    .PrintPanel(PanelPrint.Gills);
                for (int i=-2;i<=2;i++)
                {
                    var cap = new Vector2(i*9.6f,31-i*i*2.18f);
                    var stem = new Vector2(i*5,14);
                    var axis = (cap-stem).Normalized();
                    m.Bar(Brass,3,stem,cap,3.1f,4);
                    m.Bar(Carbon,3.6f,cap-axis*5,cap-axis*2,5,4);
                    Plating(mount,new(cap.X,cap.Y,0),new(10.4f,8,10),i%2==0 ? paint.Accent : paint.Trim,
                        axis.Angle()-Mathf.Pi/2,FinishMap.Spore,MobShape.Dome);
                }
                break;
            case 3: // Segmented heat shields leave the hot inner coil exposed.
                for (int j=0;j<10;j++)
                {
                    var a = Vector2.FromAngle(j*Mathf.Tau/10);
                    var b = a.Orthogonal();
                    m.Bar(Carbon,2,a*13,a*29,4,3);
                    m.Bar(Brass,2.23f,a*14,a*28,1.5f);
                    m.Plate(Iron,2.6f,3,a*24-b*7,a*37-b*3,a*32+b*8,a*24+b*6);
                    m.TrimmedPlate(paint.Primary,Brass,3.8f,2.3f,a*24-b*7,a*37-b*3,a*32+b*8,a*24+b*6);
                    m.Plate(paint.Secondary,4.1f,1,a*26-b*4.4f,a*34-b*2.6f,a*30+b*5,a*26+b*4.3f);
                    for (int k=0;k<3;k++)
                        m.Strip(new("ff8335"),4.33f,a*(28+1.8f*k)-b*2.6f,a*27+b*(.6f+1.65f*k),.72f);
                    m.Bar(paint.Trim,4.42f,a*36-b*3,a*31+b*7,2.4f);
                    m.Plate(Brass,4.7f,5,a*17-b*5.5f,a*24-b*7.6f,a*24+b*7.6f,a*17+b*5.5f);
                    m.Bar(Seal,4.95f,a*21-b*6.25f,a*21+b*6.25f,4.1f);
                    m.Strip(Gold,5.25f,a*21-b*5.67f,a*21+b*5.67f,2.54f);
                }
                break;
            case 4: // Unequal clusters leave gaps between the orbiting shards.
                for (int j=0;j<9;j++)
                {
                    var a = Vector2.FromAngle((j+.12f*(j%3))*Mathf.Tau/9);
                    var b = a.Orthogonal();
                    float r = 32+j%3*3;
                    var p = a*r;
                    m.Plate(Carbon,2.7f,3,p-a*5-b*6,p+a*5-b*2,p+a*3+b*8,p-a*4+b*5);
                    m.TrimmedPlate(j%2==0 ? paint.Primary : paint.Secondary,paint.Trim,3.6f,2,
                        p-a*5-b*6,p+a*5-b*2,p+a*3+b*8,p-a*4+b*5);
                    m.Plate(Seal,3.85f,1,p-a*3.4f-b*3.7f,p+a*4-b*1.55f,p+a*2.3f+b*6,p-a*2.6f+b*4);
                    m.Jewel(paint.Accent,3.82f,p-a*2.9f-b*3.6f,p+a*2.1f+b*6,6.2f,2.32f);
                    m.Bar(paint.Trim,4.04f,p-a*4.1f-b*3.4f,p-a*3.53f+b*4.5f,.75f);
                }
                break;
            case 5: // Expand the diadem separately from the lower wings.
                for (int s=-1;s<=1;s+=2)
                {
                    m.Bar(Iron,2,new(s*8,13),new(s*6,-4),4,4);
                    m.Bar(Alloy,3,new(s*8,13),new(s*6,-4),1.4f,2);
                }
                m.Bar(Seal,6,new(-15,14),new(15,14),8,7);
                for (int j=-2;j<=2;j++)
                {
                    var basePoint = new Vector2(j*6,15);
                    var tip = new Vector2(j*9,34-(j%2==0 ? 0 : 8));
                    var edge = (tip-basePoint).Normalized().Orthogonal();
                    var shoulder = basePoint.Lerp(tip,.63f);
                    m.Plate(Iron,2.72f,3,basePoint-edge*2.35f,shoulder-edge*2.94f,
                        tip-Vector2.Up*1.2f,shoulder+edge*2.94f,basePoint+edge*2.35f);
                    m.TrimmedPlate(paint.Trim,Brass,6.62f,4.5f,basePoint-edge*2.55f,shoulder-edge*3.35f,
                        tip,shoulder+edge*3.25f,basePoint+edge*2.45f);
                    m.Plate(Carbon,6.94f,1,basePoint,shoulder-edge*2.45f,tip-Vector2.Up*1.6f,shoulder+edge*2.45f);
                    m.Jewel(paint.Accent.Lerp(new("ffaf32"),.54f),6.91f,basePoint+Vector2.Up*2.5f,
                        tip-Vector2.Up*2.4f,3.5f,1.28f);
                }
                m.Bar(Brass,8,new(-16,15),new(16,15),5,3);
                m.Bar(Seal,8.25f,new(-15,15),new(15,15),2.4f);
                m.Strip(paint.Trim,8.56f,new(-14,15),new(14,15),1.12f);
                m.TrimmedPlate(paint.Trim,Brass,9.4f,3,new(-6,16),new(0,22),new(6,16),new(0,10));
                m.Plate(Carbon,9.68f,1,new(-4.8f,16),new(0,20.8f),new(4.8f,16),new(0,11.2f));
                m.Jewel(new("ff8d3e"),9.65f,new(0,12),new(0,20),7.3f,2.2f);
                break;
        }
        var fittings = Fit(mount,m.Bake());
        if (sector==0)
        {
            fittings.Name = "PressureGauge";
            rig.PressureGauge = fittings;
        }
    }
}
