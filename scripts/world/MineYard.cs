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

        var shaft = Site("ShaftNine",0,183,108);
        Pipe(shaft,77);
        Plate(shaft,0,77,126,"SHAFT 09",Gold);
        LiftFrame(shaft);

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

    private void LiftFrame(Node3D shaft)
    {
        using var lift = new ArmorDetails();
        lift.Bar(Steel,-7,new(-88,94),new(88,94),6,9);
        lift.Bar(ArmorDetails.Alloy,-7,new(-88,114),new(88,114),5,9);
        for (int s=-1;s<=1;s+=2)
        {
            int x = s*88;
            lift.Bar(Ink,3,new(x,-5),new(x,17),30,22);
            lift.Bar(Steel,4,new(x-12,8),new(x+12,8),7,3);
            lift.Bar(Steel,-3,new(x,65),new(x,106),13,13);
            lift.Bar(Steel,-4,new(x,42),new(s*54,77),7,11);
            for (int j=0;j<3;j++)
            {
                lift.Bar(ArmorDetails.Brass,1,new(x-8,19+5*j),new(x+8,19+5*j+s*4),3,5);
                int u = s*(88-j*27);
                lift.Bar(Steel,-8,new(u,j%2==0 ? 114 : 94),new(u-s*27,j%2==0 ? 94 : 114),5,6);
            }
            lift.Bar(ArmorDetails.Alloy,-6,new(s*102,4),new(s*102,106),3,4);
            var wheel = new Vector2(x,106);
            lift.Disc(Ink,-2,wheel,16,13);
            lift.Disc(ArmorDetails.Brass,0,wheel,13,3);
            lift.Disc(Ink,2,wheel,9,3);
            lift.Hinge(wheel,4,5);
            Strip(shaft,new(x,78,2),new(16,4,3),Gold);
        }
        // The hoist from the raid lies behind the riding plane. Leave the
        // recovered coils off the wreck: they are now powering Ren's board.
        Vector2 left = new(-72,51), right = new(65,13), bend = new(95,43);
        lift.Bar(Steel,6,right,bend,9,6);
        lift.Bar(Steel,6,bend,new(85,74),9,6);
        lift.Bar(ArmorDetails.Brass,10,new(89,60),new(87,66),10,3);
        lift.Bar(Ink,8,left,right,20,9);
        lift.Bar(Steel,13,left,right,15,2);
        lift.Bar(new("b97a38"),14,left,right,10,1);
        for (int i=0;i<10;i++)
        {
            var p = left.Lerp(right,(i+.5f)/10);
            lift.Bar(Ink,15,p+new Vector2(-4,-4),p+new Vector2(4,4),6);
            lift.Bar(Steel,16,p,p+new Vector2(3,-1-i%3),1);
        }
        foreach (var pivot in new[]{left,right})
        {
            lift.Disc(Ink,12,pivot,11,9);
            lift.Disc(ArmorDetails.Brass,17,pivot,8);
            lift.Hinge(pivot,18,6);
        }
        Fit(shaft,lift.Bake());
        Sign(shaft,new(0,101,-4),new(45,16,9),Gold,SignalMark.Forward);
    }
}
