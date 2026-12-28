using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly List<System.Action<float>> _passageMotion = new();
    internal static Vector3 PhaseCenter(Vector2 floor) => new(floor.X,40-floor.Y,-12);

    public void UpdatePassages(float time)
    {
        // The car and door follow the simulation even with motion reduced.
        foreach (var animate in _passageMotion) animate(_weather.ReducedMotion ? 0 : time);
    }

    private void BuildPassage(Node3D view, PassageTile tile)
    {
        var root = new Node3D { Name = tile.Kind.ToString(), Position = new(tile.Position.X,-tile.Position.Y,0) };
        view.AddChild(root);
        var region = MissionRoute.Regions[(int)tile.Zone];
        var rock = new Color(region.Ground);
        var accent = DeckTrim(tile.Zone);
        var batch = new Scenery(finish:GroundFinish(tile.Zone));
        var frames = new Scenery();
        bool metal = GroundFinish(tile.Zone) == FinishMap.Panel;
        if (!tile.NaturalGround) BuildRim(view,tile,false,tile.Zone);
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
        frames.Attach(root,Casting,"ServiceBays",castShadow:true);
        var layer = natural ? RockFinish(tile.Zone) : GroundFinish(tile.Zone);
        relief.Attach(view,natural ? "RockBed" : "PassageCliff",Finish(layer),bed:tile.Zone);
        for (int i=0; i<12; i++)
        {
            float x = 48+i*103;
            if (tile.OnChannel(x)) continue;
            float y = tile.GetGroundYAt(x);
            bool tall = i%4==0;
            batch.Draw(tall ? Packs[tile.Zone].Near : Packs[tile.Zone].Scatter,
                new(x,-y-12,-42),tall ? .66f : .26f,rock.Darkened(.3f),rock,ScatterSlope(tile,x));
        }

        if (tile.HasPool) BuildChannel(root,tile,batch,rock);
        if (tile.Kind == Passage.Falls || tile.BigDrop)
        {
            var water = tile.Zone switch { Biome.Desert or Biome.SunDunes => new Color("eca857"),
                Biome.Caldera => new Color("ff510e"),
                Biome.Mountain or Biome.IceFjord => new Color("86dcff"),
                Biome.Industrial => new Color("59ea99"), _ => new Color("4cbbdc") };
            var lip = tile.Lip;
            var basin = tile.Basin;
            bool snow = tile.Surface == FlowSurface.Snow;
            var curtain = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/Cascade.gdshader") };
            curtain.SetShaderParameter("tint",water);
            curtain.SetShaderParameter("sand",tile.Zone is Biome.Desert or Biome.SunDunes);
            curtain.SetShaderParameter("molten",tile.Surface == FlowSurface.Lava);
            curtain.SetShaderParameter("snow",snow);
            root.AddChild(new MeshInstance3D
            {
                Name = "Cascade", Position = new(lip.EndX+(snow ? 125 : 44),-(lip.EndY+basin.StartY)*.5f,-33),
                Mesh = new QuadMesh { Size = new(snow ? 396 : 176,basin.StartY-lip.EndY+16) }, MaterialOverride = curtain,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            bool frozen = tile.HasPool && tile.Surface == FlowSurface.Ice;
            if (frozen)
            {
                // Hang facets from the frozen lip, behind the board's plane.
                for (int i=0;i<15;i++)
                {
                    float length = 64+84*(1+Mathf.Sin(2.61f*i));
                    batch.Shards.Part(new(lip.EndX+5+i*6,-lip.EndY-length*.47f,-25),
                        new(11,length,9),water.Lerp(Ice,.45f),Mathf.Pi,finish:FinishMap.Ice,yaw:i);
                }
            }
            else _passageMotion.Add(time => curtain.SetShaderParameter("clock",snow && _weather.SteadyLights ? 0 : time));
            if (snow)
            {
                batch.Draw(Form.Snowbank,new(lip.EndX-38,-lip.EndY,-41),.73f,rock,Colors.White);
                batch.Draw(Form.Snowbank,new(lip.EndX+64,-basin.StartY,-51),1.16f,Ice,Colors.White);
            }
            _lighting.Register(root.Position+new Vector3(lip.EndX+48,-basin.StartY+36,12),water,158,snow ? .6f : 4);
            for (int i=0;!tile.HasPool && i<8;i++)
            {
                // The last spires straddle the exit slope. Seat the whole
                // cluster on the line between the two edges of its base.
                float x = 520+i*46;
                float scale = 1.5f+.9f*Mathf.Sin(i*2);
                float radius = 18*scale;
                float left = tile.GetGroundYAt(x-radius), right = tile.GetGroundYAt(x+radius);
                batch.Draw(Form.Spire,new(x,-(left+right)*.5f-28,-90),scale,rock.Darkened(.45f),rock,
                    Mathf.Atan2(left-right,2*radius));
            }
        }
        if (tile.Kind == Passage.ZeroG)
        {
            GravityField(root,tile,batch);
        }
        else if (tile.Kind == Passage.Hatch)
        {
            bool depot = PassageTile.HasDepot(tile.Zone);
            if (depot) batch.Part(new(619,-268,-46),new(520,220,9),Ink,finish:FinishMap.Bulkhead);
            else CrystalHollow(root,tile,batch);
            Box(root,new(690,-171,0),new(340,14,44),Steel,finish:FinishMap.Panel);
            using var upper = new DeckRelief(Vector2.Zero);
            upper.Lip(new(520,164),new(860,164),rock.Lerp(Steel,.35f),accent,false);
            upper.Attach(root,"CacheRoof",Finish(FinishMap.Grate),1 | TrackLayer);
            for (int i=0;i<4;i++)
            {
                float x = 562+i*85;
                batch.Part(new(x,-171,0),new(12,14,67),Steel,finish:FinishMap.Armor);
                batch.Part(new(x,-171,0),new(5,5,69),Ink,.785f);
                batch.Part(new(x,-171,0),new(2.5f,2.5f,70),accent,.785f);
            }
            var glow = depot ? new Color("ffbf71") : new Color("b279ff");
            _lighting.Register(root.Position+new Vector3(676,-286,9),glow,195,6);
            for (int i=0;i<9;i++)
            {
                float x = 405+i*55;
                if (depot)
                {
                    batch.Part(new(x,-270,-32),new(48,176,23),rock.Darkened(.5f),finish:FinishMap.Radiator);
                    batch.Part(new(x,-222,-21),new(28,4,5),accent);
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
            var panel = Box(door,new(80,-7,0),new(160,14,44),Ink,finish:FinishMap.Panel);
            panel.Layers |= TrackLayer;
            PaintSignal(panel,Gold,SignalMark.Caution);
            Box(door,new(80,0,0),new(158,2,42),Steel,finish:FinishMap.Grate);
            var hinge = new Scenery();
            hinge.Part(new(80,-13,0),new(154,3,46),Steel);
            hinge.Part(new(2,-6,0),new(14,14,49),Ink);
            using var pivots = new ArmorDetails();
            pivots.Hinge(new(2,-6),26,6);
            for (int i=1;i<=4;i++) pivots.Hinge(new(i*36,-13),23.6f,2);
            Fit(door,pivots.Bake());
            hinge.Attach(door,Casting,"HatchHinge",castShadow:true);
            _passageMotion.Add(_ => door.Rotation = new(0,0,-tile.Travel*Mathf.Pi/2));
        }
        else if (tile.Kind is Passage.Portal or Passage.GateFalls)
        {
            var field = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/PhaseGate.gdshader") };
            _passageMotion.Add(time =>
            {
                field.SetShaderParameter("clock",_weather.SteadyLights ? 0 : time);
                field.SetShaderParameter("pulse",tile.Travel*(_weather.SteadyLights ? .22f : 1));
            });
            foreach (var floor in new[] { tile.PortalEntry, tile.PortalExit })
            {
                var origin = PhaseCenter(floor);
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
                    ring.Part(dir*38,new(10,17,12),Steel,a,finish:FinishMap.Bulkhead);
                    ring.Part(dir*41,new(3,11,13),ArmorDetails.Brass,a,finish:FinishMap.Copper);
                    (lockBox ? amber : blue).Part(dir*33,new(3,12,13),Ice,a);
                    if (!lockBox) continue;
                    ring.Part(dir*43,new(14,15,16),Ink,a);
                    ring.Part(dir*44,new(9,9,18),Steel,a+.785f);
                    amber.Part(dir*44,new(4,4,19),Ice,a+.785f);
                }
                ring.Attach(gate,Casting,"PhaseRim",castShadow:true);
                blue.Attach(gate,Casting,"FieldCoils").MaterialOverride = Paint(Cyan,true);
                amber.Attach(gate,Casting,"Locks").MaterialOverride = Paint(Gold,true);
                _passageMotion.Add(time => gate.Rotation = new(0,0,_weather.SteadyLights ? 0 : time*1.8f));
            }
        }
        else if (tile.Kind is Passage.Gravity or Passage.Lift or Passage.LiftFalls)
        {
            bool isLift = tile.Kind != Passage.Gravity;
            float height = tile.LeftGroundY-tile.DockY;
            float center = -(tile.LeftGroundY+tile.DockY)/2+8;
            int braces = Mathf.RoundToInt(height/32);
            for (int i=0;i<2;i++)
            {
                float x = 452+i*176;
                batch.Part(new(x,center,-28),new(10,height+32,12),Ink,finish:FinishMap.Carbon);
                batch.Part(new(x,center,-28),new(3,height+32,14),accent);
                float dir = i*2-1;
                batch.Part(new(x+dir*9,center,-28),new(4,height+32,8),ArmorDetails.Brass,finish:FinishMap.Copper);
                if (isLift)
                    batch.Part(new(x+dir*25,center,-28),new(5,height+32,9),Steel,finish:FinishMap.Alloy);
                for (int j=0;j<=braces;j++)
                {
                    float y = -152+j*32;
                    batch.Part(new(x,y,-28),new(16,5,17),Steel);
                    batch.Part(new(x+dir*9,y,-28),new(7,9,18),Ink);
                    batch.Part(new(x+dir*9,y,-28),new(4,4,20),ArmorDetails.Alloy,.785f);
                    if (isLift)
                    {
                        if (j < braces) batch.Part(new(x+dir*17,y+16,-28),new(5,38,7),Steel,dir*.464f);
                    }
                    else
                        batch.Part(new(x-dir*5,y+15,-28),new(8,7,13),accent,-dir*.32f);
                }
                _lighting.Register(root.Position+new Vector3(540,-116+(height-22)*i,20),
                    isLift ? accent : Cyan,154,4.5f);
            }
            if (isLift)
            {
                float rim = tile.FloorSegments[1].StartX;
                Box(root,new((tile.LiftStopX+rim)/2,-tile.DockY-3,-13),
                    new(rim-tile.LiftStopX,6,19),Steel,finish:FinishMap.Grate);
                var stop = Strip(root,default,new(2,1,2),Gold);
                stop.Name = "LiftStop";
                var deck = new Node3D { Name = "LiftCar" };
                root.AddChild(deck);
                var platform = Box(deck,new(0,-PassageTile.LiftDepth/2,0),
                    new(PassageTile.LiftWidth,PassageTile.LiftDepth,48),Ink,finish:FinishMap.Grate);
                platform.Layers |= TrackLayer;
                PaintSignal(platform,Gold,SignalMark.Caution);
                var edge = Box(deck,new(0,-1.5f,0),new(PassageTile.LiftWidth,2.8f,49),Cyan);
                edge.Name = "LiftSignal";
                var idle = edge.MaterialOverride;
                var docked = Paint(Green,true);
                var lift = new Scenery();
                using var rollers = new ArmorDetails();
                lift.Part(new(0,-15,0),new(187,4,50),Ink);
                lift.Part(new(0,-19,0),new(151,6,35),Steel,finish:FinishMap.Grate);
                for (int side=-1;side<=1;side+=2)
                {
                    Cowl(deck,new(side*88,0,-13),new(21,36,15),Steel,finish:FinishMap.Bulkhead,profile:Casting);
                    Cowl(deck,new(side*88,7,-5),new(14,12,4),Ink,profile:Casting);
                    Strip(deck,new(side*88,7,-2),new(8,4,2),Cyan);
                    lift.Part(new(side*88,15,-13),new(18,4,18),Ink);
                    lift.Part(new(side*74,-23,0),new(36,6,31),Ink,side*.34f);
                    lift.Part(new(side*90,-10,0),new(14,14,52),Ink);
                    rollers.Hinge(new(side*90,-10),27,6);
                    rollers.Grille(Steel,18.5f,3,new(side*35,-19),39,6);
                }
                Fit(deck,rollers.Bake());
                lift.Attach(deck,Casting,"GuideRollers",castShadow:true);
                _passageMotion.Add(_ =>
                {
                    var top = tile.LiftTop;
                    deck.Position = new(top.X,-top.Y,0);
                    float gap = top.Y-tile.DockY;
                    stop.Visible = gap > 0;
                    if (stop.Visible)
                    {
                        stop.Position = new(tile.LiftStopX,-tile.DockY-gap/2,-10);
                        stop.Scale = new(2,gap,2);
                    }
                    edge.MaterialOverride = stop.Visible ? idle : docked;
                });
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
        batch.Attach(root,Casting,"PassageDressing",castShadow:true);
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
