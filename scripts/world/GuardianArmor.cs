using Godot;
using static ArmorDetails;

public sealed partial class PlaceholderModels
{
    private void FitActuator(WardenRig root,int side,int sector,RobotPaint paint)
    {
        int index = side<0 ? 0 : 1;
        var drive = root.Gears[index];
        drive.Position = new(side*13,6,0);
        using var rotor = new ArmorDetails(paired:true);
        rotor.Disc(Seal,10,default,6,10);
        rotor.Disc(Brass,10.5f,default,4.5f,2);
        for (int j=0;j<8;j++)
        {
            var axis = Vector2.FromAngle(Mathf.Tau*j/8);
            rotor.Bar(j%2==0 ? Alloy : Iron,11,axis*3,axis*5.7f,1.4f,2);
        }
        rotor.Hinge(default,11.4f,2.9f);
        Fit(drive,rotor.Bake());
        var cover = Plating(root,new(side*13,6,13),new(15,15,4),paint.Primary,-side*.29f,
            sector switch { 1=>FinishMap.Crystal, 2=>FinishMap.Spore, _=>FinishMap.Armor },
            sector switch { 0=>MobShape.Block, 2=>MobShape.Orb, _=>MobShape.Shoulder });
        cover.Name = side<0 ? "LeftCover" : "RightCover";
        root.Covers[index] = cover.PrintPanel(PanelPrint.Shoulder);

        // Hinged extensions use the same local space as the gun arms. Keep
        // the warning lens and projectile line clear beneath the drive.
        var fin = root.Fins[index];
        switch (sector)
        {
            case 0:
                Plating(fin,new(29*side,15,0),new(13,17,18),paint.Primary,shape:MobShape.Cylinder)
                    .PrintPanel(PanelPrint.Vent);
                Plating(fin,new(29*side,23,0),new(14,4,19),Alloy);
                break;
            case 1:
                fin.Position = new(side*26,7,0);
                Plating(fin,new(side*6,-14,0),new(9,38,10),paint.Accent,Mathf.Pi+side*.38f,
                    FinishMap.Crystal,MobShape.Shard);
                break;
            case 2:
                fin.Position = new(side*27,4,0);
                for (int j=-1;j<=1;j++)
                    Plating(fin,new(side*(j==0 ? 6 : 1),j*10,0),new(14,16,15),j==0 ? paint.Accent : paint.Primary,
                        side*.26f,FinishMap.Spore,MobShape.Orb);
                break;
            case 3:
                fin.Position = new(side*22,0,0);
                Plating(fin,new(side*6,0,0),new(11,26,12),paint.Primary,-side*.26f,
                    FinishMap.Radiator,MobShape.Bracer);
                break;
            case 4:
                // Detached plates counter-rotate between the broken outer arcs.
                Plating(fin,new(side*22,0,0),new(6,14,9),paint.Trim,-side*.22f,
                    FinishMap.Prism,MobShape.Shard);
                break;
            case 5:
                fin.Position = new(side*21,3,0);
                using (var pinion = new ArmorDetails(paired:true))
                {
                    for (int k=0;k<3;k++)
                    {
                        var tip = new Vector2(side*(14-4*k),20+4*k);
                        pinion.Bar(k==1 ? paint.Primary : paint.Trim,3,default,tip,4.6f,4);
                        pinion.Disc(Seal,4,tip,2.5f);
                        pinion.Disc(paint.Accent,4.3f,tip,1.55f);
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
                m.Bar(Iron,7,new(-29,13),new(29,13),9,8);
                m.Bar(paint.Primary,8,new(-28,15),new(28,15),5,3);
                m.Disc(Seal,9,new(0,15),7,8);
                m.Disc(paint.Trim,10,new(0,15),5.6f,2,ArmorDetails.Mark.Dial);
                for (int s=-1;s<=1;s+=2)
                {
                    m.Bar(Carbon,4,new(s*11,15),new(s*11,27),7,4);
                    m.Bar(Alloy,5,new(s*11,24),new(s*11,26),9,6);
                }
                break;
            case 1: // Low ridge and two swept quartz horns.
                for (int s=-1;s<=1;s+=2)
                {
                    m.Bar(Iron,6,new(s*4,4),new(s*18,14),7,7);
                    Plating(mount,new(s*18,17,0),new(11,36,11),paint.Accent,-s*.78f,
                        FinishMap.Crystal,MobShape.Shard);
                    Plating(mount,new(s*8,13,0),new(7,20,9),paint.Trim,-s*.41f,
                        FinishMap.Prism,MobShape.Shard);
                }
                break;
            case 2: // A broad cap, with a shorter crop of budding vents.
                Plating(mount,new(0,14,0),new(50,25,18),paint.Primary,0,FinishMap.Spore,MobShape.Dome);
                for (int i=-2;i<=2;i++)
                {
                    var cap = new Vector2(i*8,29-i*i*2.5f);
                    m.Bar(paint.Trim,3,new(i*6,11),cap,2.9f,4);
                    Plating(mount,new(cap.X,cap.Y,0),new(9,9,9),i%2==0 ? paint.Accent : paint.Trim,
                        0,FinishMap.Spore,MobShape.Orb);
                }
                break;
            case 3: // Segmented heat shields leave the hot inner coil exposed.
                for (int j=0;j<10;j++)
                {
                    var a = Vector2.FromAngle(j*Mathf.Tau/10);
                    var b = a.Orthogonal();
                    m.Bar(Carbon,2,a*13,a*28,4,3);
                    m.Plate(paint.Primary,3,4,a*24-b*7,a*37-b*3,a*32+b*8,a*24+b*6);
                    m.Bar(paint.Trim,4,a*36-b*3,a*31+b*7,2.4f);
                    m.Bar(Brass,5,a*19-b*6,a*19+b*6,3,6);
                    Box(mount,new(a.X*22,a.Y*22,4),new(2.4f,10,2),Gold,a.Angle());
                }
                break;
            case 4: // Unequal clusters leave gaps between the orbiting shards.
                for (int j=0;j<9;j++)
                {
                    var a = Vector2.FromAngle((j+.12f*(j%3))*Mathf.Tau/9);
                    var b = a.Orthogonal();
                    float r = 32+j%3*3;
                    m.Plate(j%2==0 ? paint.Primary : paint.Secondary,3,4,a*(r-4)-b*5,
                        a*(r+5)-b*2,a*(r+3)+b*7,a*(r-3)+b*5);
                    m.Bar(paint.Accent,3.4f,a*(r-2)-b*3,a*(r-2)+b*4,1.5f);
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
                    var tip = new Vector2(j*9,32-(j%2==0 ? 0 : 8));
                    m.Bar(paint.Primary,6,basePoint,tip,5,7);
                    m.Bar(Brass,7,basePoint,tip,2.4f,3);
                    m.Disc(paint.Trim,7.5f,tip,2.5f,8);
                }
                m.Bar(paint.Trim,8,new(-16,15),new(16,15),4,3);
                m.Hinge(new(0,15),9,5);
                m.Disc(paint.Accent,9.5f,new(0,15),2);
                break;
        }
        Fit(mount,m.Bake());
    }
}
