using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly List<System.Action<float>> _passageMotion = new();

    public void UpdatePassages(float time)
    {
        // Moving doors and lifts read tile.Travel directly even with motion reduced.
        foreach (var animate in _passageMotion) animate(_weather.ReducedMotion ? 0 : time);
    }

    private void BuildPassage(Node3D view, PassageTile tile)
    {
        var root = new Node3D { Name = tile.Kind.ToString(), Position = new(tile.Position.X,-tile.Position.Y,0) };
        view.AddChild(root);
        var region = MissionRoute.Regions[(int)tile.Zone];
        var rock = new Color(region.Ground);
        var accent = new Color(region.Accent);
        var batch = new Scenery(finish:GroundFinish(tile.Zone));
        var frames = new Scenery();
        bool metal = GroundFinish(tile.Zone) == FinishMap.Panel;
        BuildRim(view,tile,false,tile.Zone);
        using var relief = new DeckRelief(tile.Position);
        bool natural = RockBed(tile);
        if (natural) BuildRockBed(view,tile,relief,rock);
        else
        foreach (var s in tile.FloorSegments)
        {
            float bottom = Mathf.Max(s.StartY,s.EndY)+420;
            Vector2[] edge = [new(s.StartX,-s.StartY),new(s.EndX,-s.EndY),
                new(s.EndX,-bottom),new(s.StartX,-bottom)];
            root.AddChild(new CsgPolygon3D { Polygon = edge, Depth = 44, Position = new(0,0,22),
                Material = Paint(rock,map:GroundFinish(tile.Zone)), Layers = 1 | TrackLayer });
            (float,float) Section(float x) => (Mathf.Lerp(s.StartY,s.EndY,(x-s.StartX)/(s.EndX-s.StartX)),bottom);
            if (metal)
                MachineBays(frames,relief,Vector2.Zero,s.StartX,s.EndX,Section,rock.Lerp(Steel,.42f),accent);
            else
                relief.Cliff(s.StartX,s.EndX,Section,tile.Zone,rock);
        }
        frames.Attach(root,_box,"ServiceBays",castShadow:true);
        var layer = natural ? RockFinish(tile.Zone) : GroundFinish(tile.Zone);
        relief.Attach(view,natural ? "RockBed" : "PassageCliff",Finish(layer));
        for (int i=0; i<12; i++)
        {
            float x = 48+i*103;
            float y = tile.GetGroundYAt(x);
            bool tall = i%4==0;
            batch.Draw(tall ? Packs[tile.Zone].Near : Packs[tile.Zone].Scatter,
                new(x,-y-12,-42),tall ? .66f : .26f,rock.Darkened(.3f),rock,tall ? 0 : ScatterSlope(tile,x));
        }

        if (tile.Kind == Passage.Falls)
        {
            var water = tile.Zone switch { Biome.Desert => new Color("eca857"),
                Biome.Industrial => new Color("59ea99"), _ => new Color("4cbbdc") };
            var lip = tile.FloorSegments[0];
            var basin = tile.FloorSegments[1];
            var curtain = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/Cascade.gdshader") };
            curtain.SetShaderParameter("tint",water);
            curtain.SetShaderParameter("sand",tile.Zone == Biome.Desert);
            root.AddChild(new MeshInstance3D
            {
                Name = "Cascade", Position = new(lip.EndX+44,-(lip.EndY+basin.StartY)*.5f,-33),
                Mesh = new QuadMesh { Size = new(176,basin.StartY-lip.EndY+16) }, MaterialOverride = curtain,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            _passageMotion.Add(time => curtain.SetShaderParameter("clock",time));
            _lighting.Register(root.Position+new Vector3(lip.EndX+48,-basin.StartY+36,12),water,158,4);
            for (int i=0;i<8;i++)
            {
                // The last spires straddle the exit slope. Sink the downhill
                // edge, including the visual lift from the camera pitch.
                float x = 520+i*46;
                float scale = 1.5f+.9f*Mathf.Sin(i*2);
                float y = tile.GetGroundYAt(x+18*scale);
                batch.Draw(Form.Spire,new(x,-y-28,-90),scale,rock.Darkened(.45f),rock);
            }
        }
        else if (tile.Kind == Passage.Hatch)
        {
            bool depot = tile.Zone is Biome.Industrial or Biome.Station;
            if (depot) batch.Part(new(619,-268,-46),new(520,220,9),Ink,finish:FinishMap.Panel);
            else CrystalHollow(root,tile,batch);
            Box(root,new(690,-171,0),new(340,14,44),Steel,finish:FinishMap.Panel);
            using var upper = new DeckRelief(Vector2.Zero);
            upper.Lip(new(520,164),new(860,164),rock.Lerp(Steel,.35f),accent,false);
            upper.Attach(root,"CacheRoof",Finish(FinishMap.Grate),1 | TrackLayer);
            for (int i=0;i<4;i++)
            {
                float x = 562+i*85;
                batch.Part(new(x,-171,30),new(12,14,9),Steel);
                batch.Part(new(x,-171,35),new(5,5,2),Ink,.785f);
                batch.Part(new(x,-171,36),new(2,2,2),accent,.785f);
            }
            var glow = depot ? new Color("ffbf71") : new Color("b279ff");
            _lighting.Register(root.Position+new Vector3(676,-286,9),glow,195,6);
            for (int i=0;i<9;i++)
            {
                float x = 405+i*55;
                if (depot)
                {
                    batch.Part(new(x,-270,-24),new(48,176,6),rock.Darkened(.5f),finish:FinishMap.Panel);
                    batch.Part(new(x,-222,-18),new(28,4,3),accent);
                    batch.Draw(i%2==0 ? Form.Drum : Form.Pipes,new(x,-364,-18),.46f,Steel,accent);
                }
                else
                {
                    batch.Draw(Form.Shards,new(x,-369,-18),.42f+.23f*Mathf.Cos(i*5),rock,accent);
                    if (x>520)
                    {
                        // Grow down from the ceiling, behind the moving hatch and rider.
                        float length = 33+i%3*14, a = .16f*i-.8f;
                        var anchor = new Vector3(x,-176,-19);
                        var axis = new Vector3(Mathf.Sin(a),-Mathf.Cos(a),0);
                        batch.Shards.Part(anchor+axis*(length*.46f),new(17,length,14),rock.Lerp(glow,.28f),Mathf.Pi+a);
                        batch.Shards.Part(anchor+new Vector3(-9,-11,4),new(10,29,9),
                            rock.Lerp(accent,.46f),Mathf.Pi+a-.42f);
                    }
                }
                if (i%3==1) Halo(root,glow,125,97).Position = new(x,-337,-16);
            }
            var door = new Node3D { Name = "HatchPanel", Position = new(360,-164,0) };
            root.AddChild(door);
            Box(door,new(80,-7,0),new(160,14,44),Ink,finish:FinishMap.Panel).Layers |= TrackLayer;
            for (int i=0;i<10;i++) Box(door,new(8+i*16,-6,23),new(8,10,2),Gold,-.48f);
            Box(door,new(80,0,0),new(158,2,42),Steel);
            var hinge = new Scenery();
            hinge.Part(new(78,-13,23),new(154,3,3),Steel);
            for (int j=0;j<4;j++)
            {
                hinge.Part(new(40*j+20,-7,25),new(3,11,2),Ink);
                hinge.Part(new(40*j+20,-4,26),new(2,2,1),ArmorDetails.Alloy,.785f);
            }
            for (int j=0;j<3;j++)
                hinge.Part(new(2,-5,26+j),new Vector3(16-j*5,16-j*5,2),j==1 ? Steel : Ink,.785f);
            hinge.Attach(door,_armor,"HatchHinge",castShadow:true);
            _passageMotion.Add(_ => door.Rotation = new(0,0,-tile.Travel*Mathf.Pi/2));
        }
        else if (tile.Kind == Passage.Portal)
        {
            var field = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/PhaseGate.gdshader") };
            _passageMotion.Add(time => field.SetShaderParameter("clock",_weather.SteadyLights ? 0 : time));
            foreach (var origin in new[] { new Vector3(502,-124,-12), new Vector3(714,136,-12) })
            {
                var gate = new Node3D { Position = origin };
                root.AddChild(gate);
                gate.AddChild(new MeshInstance3D { Name = "PhaseField", Mesh = _halo,
                    Scale = new(100,100,1), MaterialOverride = field,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                _lighting.Register(root.Position+origin+Vector3.Back*25,Cyan,107,4);
                var ring = new Scenery();
                var blue = new Scenery();
                var amber = new Scenery();
                for (int i=0;i<16;i++)
                {
                    float a = i*Mathf.Tau/16;
                    var dir = new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    bool lockBox = i%4==0;
                    ring.Part(dir*38,new(10,16,12),Steel,a);
                    ring.Part(dir*39+Vector3.Back*6,new(5,12,2),Ink,a);
                    ring.Part(dir*39+Vector3.Back*7,new(2,7,1),ArmorDetails.Alloy,a);
                    (lockBox ? amber : blue).Part(dir*33+Vector3.Back*6,new(3,12,4),Ice,a);
                    if (!lockBox) continue;
                    ring.Part(dir*43,new(14,15,16),Ink,a);
                    ring.Part(dir*44+Vector3.Back*8,new(10,10,3),Steel,a+.785f);
                    ring.Part(dir*44+Vector3.Back*10,new(7,7,2),Ink,a+.785f);
                    amber.Part(dir*44+Vector3.Back*11,new(3,3,1),Ice,a+.785f);
                }
                ring.Attach(gate,_armor,"PhaseRim",castShadow:true);
                blue.Attach(gate,_box,"FieldCoils").MaterialOverride = Paint(Cyan,true);
                amber.Attach(gate,_box,"Locks").MaterialOverride = Paint(Gold,true);
                _passageMotion.Add(time => gate.Rotation = new(0,0,_weather.SteadyLights ? 0 : time*1.8f));
            }
        }
        else
        {
            for (int i=0;i<2;i++)
            {
                float x = 452+i*176;
                batch.Part(new(x,-26,-28),new(10,292,12),Ink);
                batch.Part(new(x,-26,-21),new(3,292,2),accent);
                float dir = i*2-1;
                batch.Part(new(x+dir*9,-26,-29),new(3,292,7),Steel);
                batch.Part(new(x+dir*9,-26,-24),new(1,292,3),ArmorDetails.Brass);
                for (int j=0;j<9;j++)
                {
                    float y = -152+j*32;
                    batch.Part(new(x,y,-17),new(15,4,8),Steel);
                    batch.Part(new(x,y,-12),new(6,2,2),accent);
                    batch.Part(new(x+dir*9,y,-23),new(6,9,12),Ink);
                    batch.Part(new(x+dir*9,y,-16),new(4,4,2),ArmorDetails.Alloy,.785f);
                    if (tile.Kind==Passage.Lift)
                        batch.Part(new(x+dir*16,y+12,-30),new(6,36,7),Steel,dir*.52f);
                    else
                        for (int k=-1;k<=1;k++)
                            batch.Part(new(x-dir*6,y+15+k*5,-22),new(7,3,6),k==0 ? accent : Steel,-dir*.32f);
                }
                _lighting.Register(root.Position+new Vector3(540,-116+238*i,20),
                    tile.Kind == Passage.Lift ? accent : Cyan,154,4.5f);
            }
            if (tile.Kind == Passage.Lift)
            {
                var deck = new Node3D { Name = "LiftCar" };
                root.AddChild(deck);
                Box(deck,new(0,-7,0),new(196,14,48),Steel,finish:FinishMap.Grate).Layers |= TrackLayer;
                Box(deck,new(0,-2,25),new(196,3,3),Cyan);
                var lift = new Scenery();
                var stripes = new Scenery();
                for (int i=-5;i<=5;i++) stripes.Part(new(i*16,-9,25),new(8,9,3),Ice,-.5f);
                stripes.Attach(deck,_box,"Caution").MaterialOverride = Paint(Gold,true);
                lift.Part(new(0,-15,23),new(187,4,5),Ink);
                lift.Part(new(0,-19,0),new(151,5,35),Steel);
                for (int j=-3;j<=3;j++)
                {
                    lift.Part(new(j*19,-19,18),new(15,4,3),Ink);
                    lift.Part(new(j*19,-19,20),new(10,1.3f,1),ArmorDetails.Brass);
                }
                for (int side=-1;side<=1;side+=2)
                {
                    Hull(deck,new(side*88,0,-13),new(21,36,15),Steel);
                    Hull(deck,new(side*88,7,-5),new(14,12,4),Ink);
                    Strip(deck,new(side*88,7,-2),new(8,4,2),Cyan);
                    lift.Part(new(side*88,15,-10),new(18,4,15),Ink);
                    lift.Part(new(side*88,15,-1),new(11,1.6f,2),ArmorDetails.Alloy);
                    lift.Part(new(side*74,-23,0),new(36,6,31),Ink,side*.34f);
                    for (int j=0;j<3;j++)
                    {
                        float w = 14-j*4;
                        lift.Part(new(side*90,-10,27+j),new(w,w,3),j==1 ? Steel : Ink,.785f);
                    }
                }
                lift.Attach(deck,_armor,"GuideRollers",castShadow:true);
                _passageMotion.Add(_ => deck.Position = new(540,-164+260*Mathf.SmoothStep(0,.78f,tile.Travel),0));
            }
            else
            {
                Halo(root,Cyan,177,346).Position = new(540,-28,-32);
                for (int i=0;i<6;i++)
                {
                    var arrow = new Node3D();
                    root.AddChild(arrow);
                    float offset = i*44;
                    // Keep the inverter's chevrons distinct from the bright board.
                    foreach (int side in new[] {-1,1})
                        Box(arrow,new(side*14,0,0),new(33,3.5f,4),new("47b8ea"),-side*.52f);
                    _passageMotion.Add(time => arrow.Position = new(540,-150+Mathf.PosMod(time*106+offset,264),-24));
                }
            }
        }
        batch.Attach(root,_armor,"PassageDressing",castShadow:true);
    }

    private void CrystalHollow(Node3D root, PassageTile tile, Scenery batch)
    {
        // Tuck the cave wall behind the hatch, then carry its broken roof
        // down into the exit ramp. Keep the whole outcrop behind the rider.
        var stone = new Color("51436d");
        var chamber = tile.FloorSegments[1];
        float Crest(float x) => tile.FloorSegments[0].EndY+7*Mathf.Sin(x*.057f)
            +32*(1-Mathf.SmoothStep(12,87,Mathf.Abs(x-440)))
            +147*Mathf.SmoothStep(0,172,x-chamber.EndX);
        using var cavern = new DeckRelief(Vector2.Zero);
        cavern.Cliff(chamber.StartX-28,chamber.EndX+178,
            x => (Crest(x),tile.GetGroundYAt(Mathf.Max(x,chamber.StartX+1))+42),Biome.Caves,stone);
        cavern.Attach(root,"Hollow",Finish(RockFinish(Biome.Caves)),z:-63);

        for (int i=0;i<8;i++)
        {
            float x = chamber.EndX-21+i*23;
            float twist = Mathf.Sin(i*2.4f);
            var rim = new Vector3(x,-Crest(x)-22,-52);
            batch.Rocks.Part(rim,new(64,49+14*twist,37),stone.Darkened(.09f*(i%3)),
                -.36f+.3f*twist,finish:FinishMap.Basalt,yaw:twist);
            if (i is 0 or 7 || i%3==0) continue;
            float a = .27f+.39f*twist;
            var axis = new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
            batch.Shards.Part(rim+axis*21,new(12,44+16*twist,14),
                stone.Lerp(new Color("b279ff"),.56f),-a,yaw:i);
            batch.Shards.Part(rim+axis*13+new Vector3(9,0,6),new(8,35,10),stone,-a-.51f);
        }
    }
}
