using Godot;
using static ArmorDetails;

// The surveyor, welder and lift mechanic share a chassis. Their work gear
// gives each a different outline even at the scale of the ship windows.
internal sealed class MinerModel
{
    internal enum Crew { Iva, Pa, Ma }
    internal readonly Node3D Frame, Head, Arm;
    internal readonly Color Paint;

    internal MinerModel(Node3D parent,PlaceholderModels parts,Crew who)
    {
        bool welder = who==Crew.Pa, survey = who==Crew.Iva;
        Paint = survey ? new("21cabc") : welder ? new("f48632") : new("e05b7b");
        Color shell = Paint.Darkened(.32f), lamp = new("33eeff");
        Frame = new Node3D { Name = who.ToString(), Scale = Vector3.One*(welder ? 1.11f : survey ? .94f : 1) };
        parent.AddChild(Frame);
        Head = new Node3D { Name = "Helmet", Position = new(0,11,0) };
        Frame.AddChild(Head);
        parts.Cowl(Frame,new(0,-2,0),new(welder ? 24 : 19,19,14),shell,profile:PlaceholderModels.Breastplate)
            .PrintPanel(PanelPrint.Chest);
        parts.Cowl(Frame,new(0,0,5),new(17,12,7),Paint,finish:FinishMap.Armor,profile:PlaceholderModels.Breastplate)
            .PrintPanel(PanelPrint.Chest);
        parts.Cowl(Frame,new(0,-10,0),new(18,5,14),Carbon);
        parts.Cowl(Frame,new(0,-10,7),new(6,4,2),Brass).PrintPanel(PanelPrint.Bolt);
        parts.Cowl(Frame,new(0,5,0),new(12,7,10),Iron);
        parts.Cowl(Head,new(0,1,0),new(22,16,17),Paint,finish:FinishMap.Armor,profile:PlaceholderModels.Helmet)
            .PrintPanel(end:PanelPrint.Fairing,top:PanelPrint.Crown);
        parts.Cowl(Head,new(0,0,6),new(19,10,8),Seal,profile:PlaceholderModels.LensShell);
        parts.Cowl(Head,new(0,5,5),new(23,2,12),welder ? Iron : Alloy,profile:PlaceholderModels.Casting);
        parts.Cowl(Head,new(0,-5,6),new(13,4,6),shell).PrintPanel(PanelPrint.Vent);
        var arm = new Node3D { Name = "Glove", Position = new(12,2,0) };
        Arm = arm;
        Frame.AddChild(arm);
        using var fittings = new ArmorDetails();
        for (int s=-1;s<=1;s+=2)
        {
            parts.Cowl(Head,new(10.5f*s,0,0),new(4,9,8),Iron).PrintPanel(PanelPrint.Bezel);
            parts.Cowl(Head,new(10.5f*s,0,3),new(2,5,3),Brass);
            parts.Cowl(Head,new(4*s,0,10),new(welder ? 6 : 2.6f,welder ? 2 : 4,1),lamp);
            var joint = s>0 ? arm : new Node3D { Position = new(-12,2,0), Rotation = new(-.5f,0,-.12f) };
            if (s<0) Frame.AddChild(joint);
            parts.Cowl(joint,new(0,-6,0),new(5,13,5),Iron);
            parts.Cowl(joint,default,new(9,9,12),welder ? Brass : Paint,profile:PlaceholderModels.ShoulderCap)
                .PrintPanel(PanelPrint.Shoulder);
            parts.Cowl(joint,new(0,-10,2),new(7,9,8),shell,-s*.12f).PrintPanel(PanelPrint.Vent);
            parts.Cowl(joint,new(0,-14,5),new(6,6,6),Carbon);
            parts.Cowl(Frame,new(5*s,-17,0),new(6,13,7),Carbon);
            parts.Cowl(Frame,new(5*s,-21,1),new(8,9,10),Iron).PrintPanel(PanelPrint.Bolt);
            parts.Cowl(Frame,new(5*s,-25,2),new(9,4,13),shell).PrintPanel(PanelPrint.Vent);
            fittings.Bar(Carbon,8.1f,new(s*5-3.6f,-26.6f),new(s*5+3.6f,-26.6f),1.3f,10);
            fittings.Disc(Brass,9,new(s*5,1),.67f,1,Mark.Bolt);
            fittings.Bar(Carbon,8.2f,new(s*6,4),new(s*4,-7),2,1);
            fittings.Bar(Brass,8.8f,new(s*6,3),new(s*5,0),1);
            fittings.Hinge(new(s*6,-6),8,1.6f);
        }
        fittings.Grille(Carbon,8.6f,5,new(0,-3),6,5);
        parts.Fit(Frame,fittings.Bake());
        if (survey)
        {
            // Survey mast and a single magnifying optic.
            parts.Hull(Head,new(-10,10,0),new(1,15,1),Alloy,.18f);
            parts.Cowl(Head,new(-11,17,0),new(3,3,3),lamp);
            parts.Cowl(Head,new(-4,0,10),new(9,9,4),Brass,profile:PlaceholderModels.LensShell)
                .PrintPanel(PanelPrint.Bezel);
            parts.Cowl(Head,new(-4,0,12),new(7,7,2),Seal,profile:PlaceholderModels.LensShell);
            parts.Cowl(Head,new(-4,0,13),new(4,4,1),lamp,profile:PlaceholderModels.LensShell);
        }
        else if (welder)
        {
            parts.Cowl(Head,new(0,9,0),new(22,5,14),Carbon,profile:PlaceholderModels.Casting)
                .PrintPanel(PanelPrint.Vent);
            parts.Cowl(Head,new(0,10,6),new(16,3,3),Brass);
            for (int i=-1;i<=1;i++)
                parts.Hull(Head,new(3*i,-6,9),new(1.5f,5,2),Alloy);
        }
        else
        {
            parts.Cowl(Head,new(0,7,7),new(8,7,7),Iron,profile:PlaceholderModels.Casting);
            parts.Cowl(Head,new(0,7,11),new(5,4,2),new("ffb43c"));
            for (int s=-1;s<=1;s+=2)
                parts.Hull(Frame,new(s*4,2,9),new(8,2,1),GameUi.Cream,s*.47f);
        }
    }

    internal void Pose(float time,float look,float lift)
    {
        Head.Rotation = new(.06f*Mathf.Sin(time*2),look,.07f*Mathf.Sin(time*1.35f));
        Arm.Rotation = new(-.6f-.28f*lift,0,.24f+lift*(2.04f+.22f*Mathf.Sin(time*7)));
    }
}
