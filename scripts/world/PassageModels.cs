using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly List<System.Action<float>> _passageMotion = new();
    private Vector3 _fieldRider;
    internal static Vector3 PhaseCenter(Vector2 floor) => new(floor.X,40-floor.Y,-12);

    public void UpdatePassages(float time,PlayerController rider)
    {
        _fieldRider = rider.IsDead || rider.IsRecovering || _weather.ReducedMotion ?
            new Vector3(-10000,0,0) : MissionView3D.Point(rider.RailPivot);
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
        if (tile.Kind == Passage.Falls || tile.DropsToPool)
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
        if (tile.HasField)
        {
            BuildBiomeField(root,tile,batch,rock);
        }
        else if (tile.Kind == Passage.ZeroG)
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

    private void BuildBiomeField(Node3D root,PassageTile tile,Scenery batch,Color stone)
    {
        float floor = -tile.LeftGroundY;
        if (tile.Kind==Passage.LowGravity)
        {
            FloatDebris(root,tile,stone);
            return;
        }
        if (tile.Hazards.Length>0)
        {
            foreach (var hazard in tile.Hazards) BuildTerrainHazard(root,batch,hazard,floor,stone);
            return;
        }
        bool lava = tile.Kind==Passage.Geyser;
        ShaderMaterial Flow(float x,float width,float height)
        {
            var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/BiomeField.gdshader") };
            material.SetShaderParameter("molten",lava);
            material.SetShaderParameter("sand",tile.Kind==Passage.Sandstorm);
            material.SetShaderParameter("phase",x*.017f);
            root.AddChild(new MeshInstance3D
            {
                Name = "Current", Position = new(x,floor+height*.5f,-15),
                // The gust and dust share Z = -15. Sort the tall wind sheet
                // at its foot so the tilted camera keeps dust in front.
                SortingOffset = tile.Kind==Passage.Sandstorm ? -height*.5f*MissionView3D.RideBasis.Z.Y : 0,
                Mesh = new QuadMesh { Size = new(width,height) }, MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            return material;
        }
        void Vent(float x)
        {
            if (lava) LavaCracks(root,new(x,floor+1,0));
            else ReefSchool(root,new(x,floor,-46));
            var tint = lava ? new Color("ff651b") : new Color("58faff");
            float height = lava ? PassageTile.GeyserHeight : PassageTile.JetHeight;
            var column = Flow(x,PassageTile.JetRadius*2.5f,height*1.56f);
            // A churning surface across the depth of the deck. The inner
            // wall rises into the plume, with a broken rim on the camera side.
            var mouth = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/VentMouth.gdshader") };
            mouth.SetShaderParameter("molten",lava);
            mouth.SetShaderParameter("phase",x*.017f);
            root.AddChild(new MeshInstance3D
            {
                Name = "VentMouth", Position = new(x,floor+.8f,-6),
                Mesh = new PlaneMesh { Size = new(174,54), SubdivideWidth = 59, SubdivideDepth = 23 },
                MaterialOverride = mouth, ExtraCullMargin = 48,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            for (int i=0;i<21;i++)
            {
                float a = Mathf.Tau*i/21;
                float h = (lava ? 13 : 9)+5*Mathf.Sin(i*4);
                var p = new Vector3(x+Mathf.Cos(a)*69,floor-3,Mathf.Sin(a)*23-7);
                batch.Rocks.Part(p,new(16,h,11),stone.Lerp(tint,.14f),a,yaw:i);
                if (i%3!=1) batch.Shards.Part(p+Vector3.Up*(h*.29f),new(5,6,6),tint,a,lit:true);
            }
            // A single batch carries both the continuous spray and the splash
            // from the actual contact point, even when entering from the right.
            var spray = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/VentSpray.gdshader") };
            spray.SetShaderParameter("molten",lava);
            spray.SetShaderParameter("phase",x*.017f);
            var drops = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = new QuadMesh { Size = new(2,2) }, InstanceCount = 144 };
            for (int i=0;i<drops.InstanceCount;i++) drops.SetInstanceTransform(i,Transform3D.Identity);
            root.AddChild(new MultiMeshInstance3D
            {
                Name = lava ? "Cinders" : "Bubbles", Position = new(x,floor,-10),
                Multimesh = drops, MaterialOverride = spray,
                CustomAabb = new(new(-225,-12,-12),new(450,560,24)),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            _passageMotion.Add(time =>
            {
                float burst = tile.LastVentX==x && !_weather.SteadyLights ? tile.Travel : 0;
                column.SetShaderParameter("clock",time);
                column.SetShaderParameter("burst",burst);
                mouth.SetShaderParameter("clock",time);
                mouth.SetShaderParameter("burst",burst);
                spray.SetShaderParameter("clock",time);
                spray.SetShaderParameter("burst",burst);
                if (!lava)
                {
                    var local = _fieldRider-root.Position;
                    spray.SetShaderParameter("rider",new Vector2(local.X-x,local.Y-floor));
                }
                if (burst>0) spray.SetShaderParameter("contact",tile.VentContact);
            });
            for (int j=-4;j<=4;j++)
            {
                float h = 15+Mathf.Abs(j)*5+7*Mathf.Cos(j*2);
                var p = new Vector3(x+j*13,floor-5,-31);
                batch.Rocks.Part(p,new(26,h,25),stone,j*.38f,yaw:j);
                if (Mathf.Abs(j)<2) continue;
                if (lava)
                    batch.Columns.Part(p+Vector3.Up*9,new(12,h*1.5f,14),stone.Darkened(.2f),-j*.11f,yaw:j);
                else
                    batch.Draw(Form.Tubes,p,h*.009f,stone,tint,-j*.09f);
            }
            Halo(root,tint,136,height*1.38f).Position = new(x,floor+height*.33f,-30);
            _lighting.Register(root.Position+new Vector3(x,floor+30,9),tint,132,lava ? 4.1f : 2.5f,.1f);
        }
        foreach (float x in tile.Vents) Vent(x);
        foreach (var (start,end,line) in tile.Gusts)
        {
            var wind = Flow((start+end)*.5f,end-start,line*3);
            _passageMotion.Add(time =>
            {
                wind.SetShaderParameter("clock",time);
                var local = _fieldRider-root.Position;
                wind.SetShaderParameter("rider",new Vector2((local.X-start)/(end-start),(local.Y-floor)/line));
                wind.SetShaderParameter("extent",new Vector2(end-start,line));
            });
            // Wind socks at the edges show the opposing flows even when frozen.
            foreach (float x in new[] { start,end })
            {
                batch.Part(new(x,floor+(line+40)*.5f,-25),new(3,line+40,3),Steel);
                batch.Rocks.Part(new(x,floor,-26),new(37,32,32),stone);
                foreach (int direction in new[] {-1,1})
                {
                    var cloth = new Scenery(finish:FinishMap.Canvas);
                    for (int j=0;j<5;j++)
                        cloth.Part(new(direction*(6+j*8),-j*j*.38f,0),new(16-j*2,9,14-j*2),
                            j%2==1 ? Ice : direction>0 ? Cyan : new Color("ff5225"),-direction*(Mathf.Pi/2+j*.09f));
                    var sock = cloth.Attach(root,Vessel,"Windsock");
                    sock.Position = new(x,floor+line+direction*31,-22);
                    _passageMotion.Add(time => sock.Rotation = new(0,0,.14f*Mathf.Sin(time*6+direction+x)));
                }
            }
        }
    }

    private void BuildTerrainHazard(Node3D root,Scenery ground,TerrainHazard hazard,float floor,Color stone)
    {
        var foot = new Vector3(hazard.Site,floor,-3);
        var warning = new Color("ff682e");
        var shell = hazard.Snow ? new Color("b7defc") : stone.Lightened(.14f);
        var crown = hazard.Snow ? new Color("effaff") : new Color("d48457").Lerp(stone,.36f);
        var cracks = new Scenery();
        var scatter = new Scenery();
        var body = new Scenery();
        for (int j=-4;j<=4;j++)
        {
            float n = Mathf.Cos(j*2.4f);
            ground.Rocks.Part(foot+new Vector3(j*11,-3,n*8),new(15,11+4*n,19),stone.Darkened(.3f),j,yaw:n);
            cracks.Part(new(j*9,1+n*.48f,0),new(11,2,8),warning,n*.25f,lit:true);
            scatter.Rocks.Part(new(j*9,7+12*(1+n),n*10),new(6,6+3*n,8),hazard.Roots ? stone : shell,j);
        }
        if (hazard.Roots)
        {
            SplitSoil(root,foot,hazard,stone);
            var wood = new Color("965134");
            for (int j=-1;j<=1;j++)
            {
                float x = j*18, h = j==0 ? 62 : j<0 ? 42 : 51;
                var knee = new Vector3(x-6,h*.37f,-j*4);
                var fork = new Vector3(x+5,h*.73f,0);
                ground.Limbs.Taper(foot+new Vector3(x*2,0,-24),foot+new Vector3(x,4,0),7,wood);
                body.Limbs.Taper(new(x,-4,0),knee,16,wood);
                body.Limbs.Taper(knee,fork,12,wood.Lightened(.12f));
                body.Limbs.Taper(fork,new(x-1,h,0),8,wood);
                body.Shards.Part(new(x-3,h,0),new(8,18,8),warning,.39f,lit:true);
                foreach (int side in new[] {-1,1})
                {
                    body.Shards.Part(knee+new Vector3(side*8,4,7),new(6,14,7),new("ffd092"),-side*.86f);
                    body.Leaves.Part(fork+new Vector3(side*6,3,1),new(11,22,9),new("94dc34"),-side*1.2f);
                }
            }
        }
        else
        {
            LooseBank(root,foot,hazard,shell,crown);
            // The bank of loose material descends from the back of the trail.
            // The debris reaches the riding plane as its damage window opens.
            for (int i=0;i<14;i++)
            {
                float t = i/13f;
                foreach (int side in new[] {-1,1})
                {
                    var p = foot+new Vector3(side*(125+64*t),115*t*t-8,-33-90*t);
                    ground.Rocks.Part(p,new(91,56,66),stone.Darkened(.26f),i,yaw:i);
                    ground.Rocks.Part(p+new Vector3(-side*15,23,0),new(74,28,51),shell,i*.12f,yaw:i);
                }
            }
            for (int j=-2;j<=2;j++)
            {
                float size = j==0 ? 46 : 33-Mathf.Abs(j)*6;
                var c = new Vector3(j*hazard.Radius*.42f,size*.48f,-Mathf.Abs(j)*6);
                body.Rocks.Part(c,new(size,size,size*.74f),shell,.76f*j,yaw:j);
                body.Rocks.Part(c+new Vector3(-2,size*.33f,1),new(size*.86f,size*.37f,size*.73f),crown,-.16f*j);
                body.Shards.Part(c+new Vector3(2,0,size*.31f),new(5,size*.52f,5),warning,.65f,lit:true);
            }
        }
        if (!hazard.Roots) BuildSlideSpray(root,hazard,foot,shell,crown);
        var rim = cracks.Attach(root,Casting,"Fissure");
        var chips = scatter.Attach(root,Casting,"LooseDebris");
        var front = body.Attach(root,Casting,hazard.Roots ? "Thorns" : hazard.Snow ? "SnowFront" : "Rockfall",castShadow:true);
        _passageMotion.Add(time =>
        {
            float w = hazard.Warning, t = hazard.Sweep;
            float shake = _weather.ReducedMotion ? 0 : Mathf.Sin(time*32);
            rim.Visible = w>0 && t<.85f;
            rim.Position = foot+Vector3.Back*10;
            rim.Scale = new(.32f+.68f*w,1+w*(1-t),1);
            chips.Visible = w>0 && t<.9f;
            chips.Position = foot+new Vector3(t>0 ? hazard.X-hazard.Site : 0,w*(5+shake*3),-8);
            chips.Scale = new(1+.35f*t,.24f+w*(.49f+.14f*shake)+.54f*hazard.Rise,1);
            front.Visible = w>0 && t<1;
            if (!front.Visible) return;
            float growth = hazard.Rise;
            if (hazard.Roots)
            {
                front.Position = foot;
                front.Scale = new(.75f+.25f*growth,.02f+.16f*w*(1-t)+.92f*growth,1);
                front.Rotation = new(0,0,(1-growth)*.048f*shake);
            }
            else
            {
                float back = 1-w*w;
                front.Position = foot+new Vector3(hazard.X-hazard.Site+back*70*hazard.Direction,
                    back*132-3,-back*106);
                front.Scale = new(1,Mathf.Max(.01f,1-Mathf.SmoothStep(.76f,1,t)),1);
                front.Rotation = new(0,0,hazard.Snow ? 0 : .12f*shake);
            }
        });
    }

    private void BuildSlideSpray(Node3D root,TerrainHazard hazard,Vector3 foot,Color shell,Color crown)
    {
        // Smaller chunks peel off the bank in succession. Each bounces and
        // rolls through the front, throwing powder or dust behind it.
        for (int i=0;i<7;i++)
        {
            float seed = i*.142f, radius = 5+3*(i%3);
            var rock = new Scenery();
            rock.Rocks.Part(Vector3.Zero,new(radius*2.2f,radius*2,radius*1.7f),shell,i,yaw:i);
            rock.Rocks.Part(new(0,.63f*radius,0),new(radius*1.8f,radius,radius*1.5f),crown,seed);
            var piece = rock.Attach(root,Casting,"SlideDebris",castShadow:true);
            _passageMotion.Add(_ =>
            {
                float w = hazard.Warning, t = hazard.Sweep;
                piece.Visible = w>0 && t<.92f && !_weather.ReducedMotion;
                if (!piece.Visible) return;
                float back = 1-Mathf.SmoothStep(seed*.54f,.90f+seed*.38f,w+t);
                float bounce = Mathf.Abs(Mathf.Sin(t*11+seed*8))*(1-t);
                float x = hazard.X-hazard.Site+hazard.Direction*(back*74+(seed-.45f)*hazard.Radius*2);
                piece.Position = foot+new Vector3(x,radius+back*back*144+(14+34*seed)*bounce*hazard.Rise,
                    8+7*seed-back*111);
                piece.Rotation = new(seed,t*4,hazard.Direction*(seed*4+w*3+t*12));
                piece.Scale = Vector3.One*Mathf.Max(.01f,1-Mathf.SmoothStep(.68f,.92f,t));
            });
        }
        var spray = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/SlideSpray.gdshader") };
        spray.SetShaderParameter("snow",hazard.Snow);
        var cloud = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new QuadMesh { Size = new(2,2) }, InstanceCount = 54 };
        for (int i=0;i<cloud.InstanceCount;i++) cloud.SetInstanceTransform(i,Transform3D.Identity);
        var trail = new MultiMeshInstance3D
        {
            Name = "SlideSpray", Multimesh = cloud, MaterialOverride = spray,
            CustomAabb = new(new(-200,-50,-42),new(400,230,66)),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        root.AddChild(trail);
        _passageMotion.Add(_ =>
        {
            trail.Visible = hazard.Rise>0;
            if (!trail.Visible) return;
            trail.Position = foot+Vector3.Right*(hazard.X-hazard.Site);
            spray.SetShaderParameter("amount",hazard.Rise);
            spray.SetShaderParameter("sweep",_weather.ReducedMotion ? 0 : hazard.Sweep);
            spray.SetShaderParameter("direction",hazard.Direction);
        });
    }

    private void FloatDebris(Node3D root,PassageTile tile,Color stone)
    {
        var tint = new Color("bb9aff");
        var rng = new System.Random(TileSeed(tile)^0x44524946);
        float depth = tile.RightGroundY-tile.LeftGroundY;
        int count = tile.BigDrop ? 20 : 9;
        for (int i=0;i<count;i++)
        {
            // Let the rider see things lifting off the ledge before the drop.
            // Spread the rest through the descent, well behind the board.
            bool upper = !tile.BigDrop || i<4;
            float x = upper ? PassageTile.FieldStart+42+i*(tile.BigDrop ? 84 : 112)
                : tile.Lip.EndX+92+(i%4)*177+rng.Next(-32,33);
            float y = -tile.LeftGroundY + (upper ? 81+i%2*74 : 52-(i/4-1)*depth*.29f+rng.Next(-47,48));
            var center = new Vector3(x,y,-rng.Next(53,106));
            float phase = i*2.4f, size = rng.Next(17,36);
            var pieces = new Scenery();
            if (i%5==1)
                pieces.Draw(Form.Drum,new(0,-16,0),.36f,ArmorDetails.Brass,tint);
            else if (i%5==3)
            {
                pieces.Part(Vector3.Zero,new(37,19,23),Steel,finish:FinishMap.Panel);
                for (int j=-1;j<=1;j++)
                    pieces.Part(new(13*j,0,0),new(4,22,25),j==0 ? tint : Ink,striped:j!=0,lit:j==0);
            }
            else
            {
                pieces.Asteroids.Part(Vector3.Zero,new(size*1.3f,size,size),stone.Lerp(tint,.24f),phase,yaw:i);
                pieces.Shards.Part(new(4,size*.4f,0),new(7,18,8),tint,-.34f,lit:true);
                pieces.Asteroids.Part(new(size*.75f,-14,8),new(9,12,10),stone.Lightened(.26f),i);
            }
            var debris = pieces.Attach(root,Casting,"DriftingDebris");
            float rate = .86f+rng.NextSingle()*.72f;
            // Loose salvage along both rims keeps bouncing in the weak gravity.
            bool rebound = tile.BigDrop && (i==0 || i==1 || i>=16);
            float rim = -(upper ? tile.LeftGroundY : tile.RightGroundY);
            _passageMotion.Add(time =>
            {
                float t = time*rate+phase;
                float height = center.Y+39*Mathf.Sin(t);
                if (rebound)
                {
                    float u = Mathf.PosMod(t*.33f,1);
                    height = rim+19+4*u*(1-u)*(upper ? 78 : 121);
                }
                var p = new Vector3(center.X+26*Mathf.Sin(.63f*t),height,center.Z+12*Mathf.Cos(t));
                var drift = root.Position+p-_fieldRider;
                float wake = 1-Mathf.SmoothStep(58,202,drift.Length());
                debris.Position = p + new Vector3(drift.X*.48f,38,-44)*wake;
                debris.Rotation = new(.38f*Mathf.Sin(t),.36f*t+1.3f*wake,phase+.51f*time*Mathf.Cos(phase)+wake);
            });
        }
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
