using Godot;

public sealed partial class PlaceholderModels
{
    private static void Bollard(Scenery border,Vector3 post,Color tint)
    {
        var enamel = tint.Lerp(Steel,.18f);
        border.Part(post+Vector3.Up*23,new(11,46,11),Steel);
        border.Part(post+Vector3.Up*3,new(22,11,19),Ink,finish:FinishMap.Bulkhead);
        border.Part(post+Vector3.Up*11,new(15,12,14),Steel,finish:FinishMap.Radiator);
        border.Part(post+Vector3.Up*15,new(17,4,16),Ink);
        border.Part(post+Vector3.Up*39,new(14,11,14),Ink);
        border.Part(post+Vector3.Up*39,new(15,5,15),enamel);
        border.Part(post+Vector3.Up*47,new(17,7,16),Steel);
        border.Part(post+new Vector3(0,26,6),new(4,13,2),Ink);
        border.Part(post+new Vector3(0,25,7),new(2,5,2),enamel);
        border.Part(post+new Vector3(0,8,8),new(4,4,2),ArmorDetails.Alloy,.78f);
    }

    // Keep the mast behind the deck and low enough to read under the radio.
    private Node3D Marker(Node3D view,LevelTile tile,string name,float x,float radius)
    {
        var foot = tile.GlobalPosition+new Vector2(x,tile.GetGroundYAt(x));
        ReserveSignal(foot.X,radius);
        var post = new Node3D { Name = $"{name}{(int)(tile.Position.X/MissionRoute.Width)}",
            Position = MissionView3D.Point(foot,-42) };
        view.AddChild(post);
        return post;
    }

    private static void Mast(Scenery parts,float height)
    {
        parts.Part(new(0,height*.5f-5,0),new(15,height+15,13),Ink,finish:FinishMap.Bulkhead);
        parts.Part(new(0,height*.5f,7),new(8,height,3),Steel);
        parts.Part(new(0,3,0),new(28,35,21),Steel,finish:FinishMap.Bulkhead);
        parts.Part(new(0,height-15,7),new(21,9,6),ArmorDetails.Alloy);
        parts.Part(new(0,height-22,9),new(16,5,6),Steel);
    }

    private static Label3D RouteLabel(Node3D parent,string text,Vector3 at,float height,float width,Color tint)
    {
        const int size = 64;
        text = text.ToUpperInvariant();
        float scale = Mathf.Min(height/size,width/GameUi.Display.GetStringSize(text,fontSize:size).X);
        var label = new Label3D { Name="Caption",Text=text,Font=GameUi.Display,FontSize=size,PixelSize=scale,
            Position=at,Modulate=tint,OutlineModulate=Ink,OutlineSize=3 };
        parent.AddChild(label);
        return label;
    }

    internal (Label3D, MeshInstance3D) GantryBoard(Node3D rig,ArmorDetails fittings,float x,float postOffset,bool start, MissionGoal goal)
    {
        bool guardian = !start && MissionRoute.Guardian(goal);
        var accent = start ? Cyan : guardian ? Gold : Ice;
        Cowl(rig,new(x,126,3),new(157,31,9),Ink,finish:FinishMap.Carbon,profile:Casting);
        string text = start ? "Start" : !guardian ? "Extraction" : goal == MissionGoal.Boss ? "Guardian" : "Sentinel";
        var caption = RouteLabel(rig,text,new(x-17,126,9),start ? 18 : 15,106,Ice);
        var lens = Cowl(rig,new(x+51,126,8),new(37,16,3),Ink);
        PaintSignal(lens,accent,guardian ? SignalMark.Caution : SignalMark.Forward);
        for (int s=-1;s<=1;s+=2)
        {
            float post = s*postOffset;
            fittings.Bar(accent,8,new(x+s*74,117),new(x+s*74,135),3,2);
            fittings.Bar(Ink,13,new(post,100),new(post,133),14,4);
            for (int i=0;i<3;i++)
                fittings.Bar(accent,14,new(post-4,106+i*9),new(post+4,108+i*9),5,2);
        }
        return (caption,lens);
    }

    internal static void OpenGantry(Label3D caption,MeshInstance3D lens)
    {
        caption.Text = "EXTRACTION";
        caption.PixelSize = 106/GameUi.Display.GetStringSize(caption.Text,fontSize:caption.FontSize).X;
        caption.Modulate = Green;
        PaintSignal(lens,Green,SignalMark.Forward);
    }

    private void Destination(Node3D view,LevelTile tile,string name,Color tint)
    {
        const float y = 112;
        var sign = Marker(view,tile,"Destination",MissionRoute.Width/2,80);
        var parts = new Scenery();
        Mast(parts,y);
        parts.Part(new(0,y,6),new(158,36,10),Steel);
        parts.Part(new(0,y,11),new(154,32,5),Ink,finish:FinishMap.Carbon);
        parts.Part(new(0,y+14,14),new(148,3,3),tint);
        for (int s=-1;s<=1;s+=2)
        {
            parts.Part(new(s*74,y-1,14),new(3,18,3),tint);
            parts.Branch(new(0,y-36,1),new(s*30,y-13,1),6,Steel,FinishMap.Alloy);
            parts.Branch(new(s*5,36,3),new(s*19,0,3),7,Steel,FinishMap.Bulkhead);
        }
        for (int k=0;k<3;k++) parts.Part(new(0,49+k*8,10),new(10,4,2),tint,.32f);
        parts.Part(new(0,10,10),new(23,12,4),Ink);
        parts.Part(new(0,9,12),new(17,4,3),tint);
        DestinationIcon(parts,new(-57,y-1,14),tile.Zone,tint);
        parts.Attach(sign,Casting,"Sign",castShadow:true);
        RouteLabel(sign,name,new(14,y-1,15),15,108,Ice);
    }

    private static void DestinationIcon(Scenery parts,Vector3 p,Biome zone,Color tint)
    {
        parts.Part(p,new(24,22,3),tint,lit:true);
        void Stroke(float x,float y,float w,float h,float angle=0) =>
            parts.Part(p+new Vector3(x,y,2),new(w,h,2),Ink,angle);
        switch (zone)
        {
            case Biome.Industrial: case Biome.City:
                for (int j=-1;j<=1;j++) Stroke(j*6,j,4,12+j*3);
                Stroke(0,-6,19,4);
                break;
            case Biome.GunDeck:
                Stroke(0,-6,18,4);
                Stroke(-3,-2,10,6);
                Stroke(2,3,16,4,.46f);
                break;
            case Biome.Jungle: case Biome.Wildwood: case Biome.Hills:
                Stroke(-4,-4,3,13,-.78f);
                Stroke(1,1,12,12);
                Stroke(5,5,7,7);
                parts.Part(p+new Vector3(-1,-1,3),new(1.7f,11,1),tint,-.78f,lit:true);
                break;
            case Biome.Ruins: case Biome.Outpost: case Biome.Hangar:
                Stroke(0,7,11,3);
                Stroke(0,4,18,4);
                for (int s=-1;s<=1;s+=2) Stroke(s*6,-2,4,12);
                break;
            case Biome.Desert: case Biome.SunDunes: case Biome.Asteroid:
                Stroke(0,1,11,11,.785f);
                Stroke(0,-7,19,3);
                break;
            case Biome.Underwater: case Biome.Abyss:
                for (int j=-1;j<=1;j++)
                    for (int s=-1;s<=1;s+=2) Stroke(s*4,5*j,10,3,s*.33f);
                break;
            case Biome.Station: case Biome.Dynamo: case Biome.Reactor:
                Stroke(-2,4,5,11,-.62f);
                Stroke(0,0,11,4);
                Stroke(2,-4,5,11,-.62f);
                break;
            case Biome.Caves: case Biome.Barrens:
                Stroke(0,0,5,17);
                for (int s=-1;s<=1;s+=2) Stroke(s*6,-2,3,12,-s*.36f);
                break;
            default: // Peaks and outcrops
                for (int s=-1;s<=1;s+=2) Stroke(s*4,0,5,17,s*.53f);
                break;
        }
    }

    private static void Checks(Scenery parts,Vector3 p,int columns,int rows,float size,Color tint)
    {
        parts.Part(p,new(columns*size+5,rows*size+4,4),Ink);
        for (int j=0;j<rows;j++)
            for (int i=j%2;i<columns;i+=2)
                parts.Part(p+new Vector3((i-(columns-1)*.5f)*size,(j-(rows-1)*.5f)*size,2),
                    new(size,size,2),tint,lit:true);
    }

    internal void ForkSign(Node3D view,LevelTile tile,MineralPickup upper,MineralPickup lower)
    {
        // The first suspended span starts at least 108 px into a grind line.
        // Leave room to read the sign before either the jump or the descent.
        const float y = 91;
        var post = Marker(view,tile,"CacheFork",46,39);
        var frame = new Scenery();
        Mast(frame,y);
        frame.Part(new(0,y,7),new(76,54,12),Steel);
        frame.Part(new(0,y,13),new(72,50,3),Ink,finish:FinishMap.Carbon);
        frame.Part(new(0,y,15),new(70,2,2),Steel);
        frame.Attach(post,Casting,"Housing",castShadow:true);
        var face = new Scenery();
        for (int s=-1;s<=1;s+=2)
        {
            float row = y+s*12;
            var tint = EquipmentArt.Mineral(s>0 ? upper.Mineral : lower.Mineral);
            face.Part(new(-33,row,15),new(3,18,2),tint,lit:true);
            face.Part(new(20,row,15),new(19,3,2),Ice,s*.65f,lit:true);
            face.Part(new(22,row+s*5,15),new(12,3,2),Ice,lit:true);
            face.Part(new(27,row,15),new(3,12,2),Ice,lit:true);
        }
        var lights = face.Attach(post,Casting,"CacheChoices");
        void Icon(string name,float x,float height)
        {
            var texture = EquipmentArt.Icon(name);
            lights.AddChild(new Sprite3D { Name = name, Texture = texture, PixelSize = 20f/texture.GetWidth(),
                Position = new(x,height,16) });
        }
        Icon(upper.Mineral.ToString(),-21,y+12);
        Icon("Scrap",-1,y+12);
        Icon(lower.Mineral.ToString(),-21,y-12);
        upper.Collected += lights.Hide;
        lower.Collected += lights.Hide;
    }

    private void EventFinish(Node3D view,LevelTile tile)
    {
        const float y = 73;
        var post = Marker(view,tile,"EventFinish",RideEvents.GateX,28);
        var parts = new Scenery();
        Mast(parts,y);
        parts.Part(new(0,34,10),new(5,44,3),Cyan,lit:true);
        parts.Part(new(0,y,8),new(54,34,12),Steel);
        Checks(parts,new(0,y,15),5,3,8,Cyan);
        // The upper flag can pass behind the timer on an uphill approach.
        Checks(parts,new(0,13,15),4,2,6,Cyan);
        parts.Part(new(0,0,42),new(27,4,68),Ink);
        for (int s=-1;s<=1;s+=2)
        {
            parts.Part(new(0,y+s*15,16),new(51,3,4),Cyan,lit:true);
            parts.Part(new(s*9,1,42),new(4,4,68),Cyan,lit:true);
        }
        parts.Attach(post,Casting,"TimingLine");
    }

    private static void RaceFinish(Node3D gate)
    {
        // Races score the crossing even if the rider clears the whole arch.
        var parts = new Scenery();
        Checks(parts,new(0,373,-18),2,64,10,Ice);
        for (int s=-1;s<=1;s+=2) parts.Part(new(s*13,373,-18),new(3,644,4),Cyan,lit:true);
        parts.Attach(gate,Casting,"RaceFinish");
    }
}
