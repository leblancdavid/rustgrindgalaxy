using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    // Put the clues just ahead of their radio lines, behind the riding plane.
    // All four are scenery: a jump or a grind can pass any of them.
    internal void BuildMineYard(Node3D view, IReadOnlyList<LevelTile> tiles)
    {
        Node3D Site(string name, int stretch, float x, float radius)
        {
            var tile = tiles[stretch];
            var foot = tile.GlobalPosition + new Vector2(x,tile.GetGroundYAt(x));
            ReserveSignal(foot.X,radius);
            _backdrop.Reserve(foot.X,radius,radius);
            var prop = new Node3D { Name = name, Position = MissionView3D.Point(foot,-34) };
            view.AddChild(prop);
            return prop;
        }
        void Plate(Node3D site, float x, float y, float width, string text, Color color)
        {
            Cowl(site,new(x,y,0),new(width,24,13),Ink,profile:Casting);
            Strip(site,new(x,y-11,7),new(width-10,1,1),color);
            site.AddChild(new Label3D { Text = text, Position = new(x,y,8), Font = GameUi.Display,
                PixelSize = .34f, FontSize = 38, Modulate = color, OutlineSize = 0 });
        }
        void Pipe(Node3D site, float y)
        {
            Cowl(site,new(0,y,-9),new(194,12,12),new("ae6643"),finish:FinishMap.Copper);
            foreach (int x in new[] { -88,88 })
            {
                Cowl(site,new(x,y/2-4,-9),new(12,y+17,12),Steel,finish:FinishMap.Bulkhead);
                Cowl(site,new(x,y,-9),new(17,19,18),Ink,profile:Casting);
                Box(site,new(x,y,-.3f),new(10,6,2),ArmorDetails.Brass);
            }
        }

        var shaft = Site("ShaftNine",0,183,105);
        Pipe(shaft,77);
        Plate(shaft,0,77,126,"SHAFT 09",Gold);

        var bays = Site("ChargingBays",3,196,129);
        string[] names = ["IVA","PA","MA"];
        for (int i=0;i<names.Length;i++)
        {
            int x = (i-1)*81;
            Cowl(bays,new(x,34,-8),new(74,84,19),Steel,finish:FinishMap.Bulkhead,profile:Casting);
            Cowl(bays,new(x,34,0),new(55,61,9),Ink,finish:FinishMap.Radiator);
            Hull(bays,new(x,6,6),new(70,10,20),ArmorDetails.Iron);
            // Unoccupied cradles, with an unplugged lead hanging in each one.
            Box(bays,new(x+13,54,6),new(3,22,3),ArmorDetails.Carbon);
            Cowl(bays,new(x+13,40,6),new(9,11,6),ArmorDetails.Alloy);
            for (int s=-1;s<=1;s+=2)
                Box(bays,new(x+13+s*2,33,6),new(1.5f,6,3),ArmorDetails.Brass);
            Plate(bays,x,74,73,names[i],new("b6d8ea"));
        }

        var recorder = Site("PipeRecorder",5,183,105);
        Pipe(recorder,111);
        Cowl(recorder,new(0,111,0),new(104,41,13),Steel,finish:FinishMap.Bulkhead);
        Cowl(recorder,new(0,111,6),new(94,33,5),Ink);
        Strip(recorder,new(0,111,9),new(82,1,1),Cyan);
        // The two pairs on Iva's recorder match the trace in the opening.
        foreach (int x in new[] { -31,-19,19,31 })
            for (int b=-1;b<=1;b++)
                Strip(recorder,new(x+3*b,111,10),new(2,b==0 ? 22 : 9,1),Cyan);

        var berth = Site("EmptyBerth",6,224,147);
        Pipe(berth,75);
        Plate(berth,0,75,126,"BERTH 06",Gold);
        for (int path=0;path<3;path++)
            for (int step=0;step<10;step++)
            {
                var tread = Box(berth,new(13*step-138+path*11,.5f,17+path*14+step%2*5),
                    new(8,.6f,4),new("aa8067"),finish:FinishMap.Grate);
                tread.RotationDegrees = new(0,-8+step%2*16,0);
                tread.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }
    }
}
