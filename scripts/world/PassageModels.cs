using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly List<System.Action<float>> _passageMotion = new();

    public void UpdatePassages(float time)
    {
        foreach (var animate in _passageMotion) animate(time);
    }

    private void BuildPassage(Node3D view, PassageTile tile)
    {
        var root = new Node3D { Name = tile.Kind.ToString(), Position = new(tile.Position.X,-tile.Position.Y,0) };
        view.AddChild(root);
        var region = MissionRoute.Regions[(int)tile.Zone];
        var rock = new Color(region.Ground);
        var accent = new Color(region.Accent);
        var batch = new Scenery();
        var track = new Scenery();
        using var relief = new DeckRelief(tile.Position);
        foreach (var s in tile.FloorSegments)
        {
            float bottom = Mathf.Max(s.StartY,s.EndY)+420;
            Vector2[] edge = [new(s.StartX,-s.StartY),new(s.EndX,-s.EndY),
                new(s.EndX,-bottom),new(s.StartX,-bottom)];
            root.AddChild(new CsgPolygon3D { Polygon = edge, Depth = 44, Position = new(0,0,22),
                Material = Paint(rock), Layers = 1 | TrackLayer });
            relief.Cliff(s.StartX,s.EndX,x => (Mathf.Lerp(s.StartY,s.EndY,(x-s.StartX)/(s.EndX-s.StartX)),bottom),tile.Zone,rock);
            var diff = edge[1]-edge[0];
            var mid = (edge[0]+edge[1])*.5f;
            track.Part(new(mid.X,mid.Y-4,0),new(diff.Length(),8,45),rock.Lerp(accent,.44f),diff.Angle());
        }
        relief.Attach(view,"PassageCliff",Finish(tile.Zone));
        for (int i=0; i<12; i++)
        {
            float x = 48+i*103;
            float y = tile.GetGroundYAt(x);
            batch.Draw(i%4==0 ? Packs[tile.Zone].Near : Packs[tile.Zone].Scatter,
                new(x,-y-8,-42),i%4==0 ? .66f : .26f,rock.Darkened(.3f),rock);
        }

        if (tile.Kind == Passage.Falls)
        {
            var water = tile.Zone switch { Biome.Desert => new Color("eca857"),
                Biome.Industrial => new Color("59ea99"), _ => new Color("4cbbdc") };
            var spray = water.Lightened(.68f);
            for (int i=0; i<12; i++)
            {
                float x = 413+i*9;
                batch.Part(new(x,-344,-39),new(11,360,14),water.Darkened(.055f*(i*7%5)));
                batch.Part(new(x,-164,-40),new(12,10,18),spray,.17f*Mathf.Sin(i));
                var stream = Box(root,new(x,0,-29),new(2+i%4,25+i%5*8,2),spray);
                var foam = Box(root,new(x,-520,-26),new(24,16,20),spray,i);
                float phase = i*37;
                _passageMotion.Add(time =>
                {
                    stream.Position = new(x,-192-Mathf.PosMod(time*320+phase,306),-29);
                    foam.Position = new(x,-517+6*Mathf.Sin(time*6+phase),-26);
                });
            }
            for (int i=0;i<8;i++)
                batch.Draw(Form.Spire,new(520+i*46,-550,-90),1.5f+.9f*Mathf.Sin(i*2),rock.Darkened(.45f),rock);
        }
        else if (tile.Kind == Passage.Hatch)
        {
            bool depot = tile.Zone is Biome.Industrial or Biome.Station;
            batch.Part(new(619,-268,-32),new(520,220,9),Ink);
            track.Part(new(690,-171,0),new(340,14,44),Steel);
            batch.Part(new(690,-165,22),new(340,3,3),accent);
            for (int i=0;i<9;i++)
            {
                float x = 405+i*55;
                if (depot)
                {
                    batch.Part(new(x,-270,-24),new(48,176,6),rock.Darkened(.5f));
                    batch.Part(new(x,-222,-18),new(28,4,3),accent);
                    batch.Draw(i%2==0 ? Form.Drum : Form.Pipes,new(x,-364,-18),.46f,Steel,accent);
                }
                else
                {
                    batch.Draw(Form.Shards,new(x,-369,-18),.42f+.23f*Mathf.Cos(i*5),rock,accent);
                    if (x>520) batch.Part(new(x,-190,-19),new(16,32+i%3*14,12),rock.Darkened(.35f),.16f*i-.8f);
                }
            }
            var door = new Node3D { Name = "HatchPanel", Position = new(360,-164,0) };
            root.AddChild(door);
            Box(door,new(80,-7,0),new(160,14,44),Ink).Layers |= TrackLayer;
            for (int i=0;i<10;i++) Box(door,new(8+i*16,-6,23),new(8,10,2),Gold,-.48f);
            Box(door,new(80,0,0),new(158,2,42),Steel);
            _passageMotion.Add(_ => door.Rotation = new(0,0,-tile.Travel*Mathf.Pi/2));
        }
        else if (tile.Kind == Passage.Portal)
        {
            foreach (var origin in new[] { new Vector3(502,-124,-12), new Vector3(714,136,-12) })
            {
                var gate = new Node3D { Position = origin };
                root.AddChild(gate);
                for (int i=0;i<16;i++)
                {
                    float a = i*Mathf.Tau/16;
                    var dir = new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    Box(gate,dir*38,new(9,14,12),Steel,a);
                    Box(gate,dir*33+Vector3.Back*6,new(3,12,4),i%4==0 ? Gold : Cyan,a);
                }
                _passageMotion.Add(time => gate.Rotation = new(0,0,time*1.8f));
            }
        }
        else
        {
            for (int i=0;i<2;i++)
            {
                float x = 452+i*176;
                batch.Part(new(x,-26,-28),new(10,292,12),Ink);
                batch.Part(new(x,-26,-21),new(3,292,2),accent);
                for (int j=0;j<9;j++) batch.Part(new(x,-152+j*32,-17),new(15,4,8),Steel);
            }
            if (tile.Kind == Passage.Lift)
            {
                var deck = new Node3D { Name = "LiftCar" };
                root.AddChild(deck);
                Box(deck,new(0,-7,0),new(196,14,48),Steel).Layers |= TrackLayer;
                Box(deck,new(0,-2,25),new(196,3,3),Cyan);
                for (int i=-5;i<=5;i++) Box(deck,new(i*16,-9,25),new(8,9,3),Gold,-.5f);
                _passageMotion.Add(_ => deck.Position = new(540,-164+260*Mathf.SmoothStep(0,.78f,tile.Travel),0));
            }
            else
            {
                for (int i=0;i<6;i++)
                {
                    var arrow = new Node3D();
                    root.AddChild(arrow);
                    float offset = i*44;
                    foreach (int side in new[] {-1,1})
                        Box(arrow,new(side*14,0,0),new(33,5,4),Cyan,-side*.52f);
                    _passageMotion.Add(time => arrow.Position = new(540,-150+Mathf.PosMod(time*106+offset,264),-24));
                }
            }
        }
        track.Attach(root,_armor,"PassageTrack").Layers |= TrackLayer;
        batch.Attach(root,_armor,"PassageDressing");
    }
}
