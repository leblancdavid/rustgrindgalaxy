using Godot;

public sealed partial class PlaceholderModels
{
    private static readonly Color WallLight = new("b690ff");
    private const float WallWidth = RideWall.Right-RideWall.Left;

    private void BuildRideWall(Node3D view,LevelTile tile)
    {
        var origin = MissionView3D.Point(tile.GlobalPosition+new Vector2(RideWall.Left,tile.LeftGroundY));
        float center = origin.X+WallWidth/2;
        _backdrop.Reserve(center,WallWidth/2+82,WallWidth/2+82);
        _deckProps.Reserve(center,WallWidth/2+60,WallWidth/2+60);

        var zone = tile.Zone;
        var batch = new Scenery(_foliage,GroundFinish(zone));
        var body = new Color(MissionRoute.Regions[(int)zone].Ground).Lerp(_wash,.12f);
        int seed = TileSeed(tile);
        var prop = new WallProp(batch,origin,zone,body,DeckTrim(zone),new System.Random(seed^0x57414c4c));
        var form = prop.Build((seed&1)!=0);
        var model = batch.Attach(view,Casting,$"RideWall{(int)(tile.Position.X/MissionRoute.Width)}");
        model.SetMeta("profile",form.ToString());

        // Rigid pieces use the same mission clock as the leaves, so a single
        // arrow crossing a seam keeps its shape even when the game is paused.
        var face = new Vector4(origin.X,origin.Y+RideWall.Bottom,WallWidth,RideWall.Lip-RideWall.Bottom);
        void Mark(GeometryInstance3D part)
        {
            part.MaterialOverride = _foliage;
            part.SetInstanceShaderParameter("ride_face",face);
        }
        Mark(model);
        foreach (GeometryInstance3D part in model.GetChildren()) Mark(part);
    }

    private enum WallForm
    {
        Ledge, Crags, Fault, Crystals, Crater, Trunk, Fungi, Reef, Temple, Gate,
        Kilns, Tanks, Coils, Magazine, Solar, Radiators, Cargo, Shutters, Bunker, Hotel
    }

    // Local X starts at the catch point. Sink the feet into the rear shoulder
    // and let the silhouette continue above and to either side of the ride.
    private sealed class WallProp(Scenery batch,Vector3 origin,Biome zone,Color body,Color trim,System.Random rng)
    {
        private const float W = WallWidth, H = RideWall.Lip;
        private readonly Color _dark = body.Lerp(Ink,.61f).Darkened(.28f);
        private readonly Color _metal = body.Lerp(new Color("a6b5be"),.42f);
        private Vector3 P(float x,float y,float z) => origin+new Vector3(x,y,z);
        private void Plate(float x,float y,float z,float w,float h,float depth,Color paint,
            FinishMap map=FinishMap.Alloy,bool lit=false,bool striped=false) =>
            batch.Part(P(x,y,z),new(w,h,depth),paint,finish:map,lit:lit,striped:striped);
        private void Local(Form kind,float x,float y,float z,float scale) =>
            batch.Draw(kind,P(x,y,z),scale,body,trim);

        public WallForm Build(bool alternate)
        {
            var (form,crest) = zone switch
            {
                Biome.Industrial => alternate ? (WallForm.Kilns,Form.Stack) : (WallForm.Radiators,Form.Derrick),
                Biome.Station => alternate ? (WallForm.Solar,Form.Antenna) : (WallForm.Radiators,Form.Dish),
                Biome.Jungle => alternate ? (WallForm.Trunk,Form.Fern) : (WallForm.Ledge,Form.Palm),
                Biome.Hills => alternate ? (WallForm.Ledge,Form.Sunflower) : (WallForm.Crags,Form.Broadleaf),
                Biome.Desert => alternate ? (WallForm.Ledge,Form.Yucca) : (WallForm.Crags,Form.Cactus),
                Biome.Mountain => alternate ? (WallForm.Crags,Form.Fir) : (WallForm.Ledge,Form.Windsock),
                Biome.Underwater => alternate ? (WallForm.Reef,Form.SeaFan) : (WallForm.Crags,Form.Coral),
                Biome.Caves => alternate ? (WallForm.Crystals,Form.Geode) : (WallForm.Fungi,Form.Shards),
                Biome.Ruins => alternate ? (WallForm.Gate,Form.Obelisk) : (WallForm.Temple,Form.SunShrine),
                Biome.City => alternate ? (WallForm.Hotel,Form.Antenna) : (WallForm.Solar,Form.Tower),
                Biome.Asteroid => alternate ? (WallForm.Crater,Form.CoreDrill) : (WallForm.Crystals,Form.Cairn),
                Biome.Barrens => alternate ? (WallForm.Fault,Form.Geode) : (WallForm.Crags,Form.Cairn),
                Biome.Outpost => alternate ? (WallForm.Tanks,Form.Antenna) : (WallForm.Bunker,Form.Radome),
                Biome.Hangar => alternate ? (WallForm.Cargo,Form.Loader) : (WallForm.Shutters,Form.Derrick),
                Biome.GunDeck => alternate ? (WallForm.Magazine,Form.Loader) : (WallForm.Bunker,Form.Magazine),
                Biome.Reactor => alternate ? (WallForm.Radiators,Form.CoolantPump) : (WallForm.Tanks,Form.Stack),
                Biome.Caldera => alternate ? (WallForm.Fault,Form.Geode) : (WallForm.Crags,Form.Spire),
                Biome.Dynamo => alternate ? (WallForm.Coils,Form.TeslaCoil) : (WallForm.Solar,Form.Collector),
                Biome.SunDunes => alternate ? (WallForm.Crystals,Form.SunAloe) : (WallForm.Ledge,Form.Obelisk),
                Biome.Abyss => alternate ? (WallForm.Fungi,Form.LanternCaps) : (WallForm.Fault,Form.Geode),
                Biome.IceFjord => alternate ? (WallForm.Crystals,Form.Serac) : (WallForm.Fault,Form.Fir),
                Biome.Wildwood => alternate ? (WallForm.Trunk,Form.Pitcher) : (WallForm.Fungi,Form.Broadleaf),
                _ => throw new System.ArgumentOutOfRangeException(nameof(zone))
            };

            switch (form)
            {
                case WallForm.Trunk: Trunk(); break;
                case WallForm.Reef: case WallForm.Fungi: Colony(form==WallForm.Reef); break;
                case WallForm.Gate: case WallForm.Temple: Shrine(form==WallForm.Gate); break;
                case WallForm.Magazine: Magazine(); break;
                case WallForm.Kilns: case WallForm.Tanks: case WallForm.Coils:
                    Vessels(form); break;
                case WallForm.Cargo: case WallForm.Shutters: case WallForm.Hotel:
                case WallForm.Radiators: case WallForm.Bunker: case WallForm.Solar:
                    Building(form); break;
                case WallForm.Ledge: case WallForm.Crags: case WallForm.Crater:
                case WallForm.Fault: case WallForm.Crystals:
                    Outcrop(form); break;
            }
            // A local landmark on the crest and smaller growth or equipment
            // around the foot tie the large prop into the shoulders of the route.
            Local(crest,rng.Next(62,251),H-8,-72,.95f);
            // One rack per gun deck wall: on the bunker roof or in front
            // of the hoist's diagonal brace, clear of the left guide.
            if (form==WallForm.Magazine) Local(Form.Magazine,-58,-5,-23,.5f);
            else if (crest!=Form.Magazine) Local(RegionalProp(zone),-57,-10,zone==Biome.Asteroid ? -68 : -46,.9f);
            Local(Packs[zone].Near,W+50,-17,-71,.91f);
            return form;
        }

        private void Outcrop(WallForm form)
        {
            bool snow = zone is Biome.Mountain or Biome.IceFjord;
            bool grass = zone is Biome.Hills or Biome.Jungle;
            bool lava = zone==Biome.Caldera;
            var stone = grass ? new Color("76604d").Lerp(body,.26f) : body;
            var map = grass ? FinishMap.Lichen : GroundFinish(zone);
            // A shaded, continuous mass behind the exposed strata lets the
            // seams fall at different angles without holes behind the rider.
            batch.Columns.Part(P(W*.48f,83,-81),new(W+109,283,68),stone.Darkened(.23f),finish:map);
            int count = form switch
            {
                WallForm.Ledge => 0, WallForm.Crater => 3, WallForm.Crags => 3,
                WallForm.Fault => 4, _ => 5
            };
            float step = W/Mathf.Max(1,count);
            float dip = rng.Next(9,23)*.01f*(rng.Next(2)==0 ? -1 : 1);
            for (int i=0;i<count;i++)
            {
                float x = (i+.5f)*step;
                float height = H+rng.Next(-1,16);
                float tilt = rng.Next(-7,8)*.01f;
                var tint = stone.Darkened(.065f*rng.Next(5));
                x += rng.Next(-9,10);
                float z = rng.Next(-66,-52);
                if (form==WallForm.Crater)
                    batch.Asteroids.Part(P(x,rng.Next(57,130),z),new(211,322,61),tint,tilt*8,yaw:i*Mathf.Pi);
                else if (form==WallForm.Crags)
                {
                    float seam = rng.Next(68,157);
                    float w = rng.Next(163,215);
                    batch.Columns.Part(P(x,seam/2,z),new(w,seam+72,60),tint,dip+tilt,finish:map,yaw:i*Mathf.Pi);
                    batch.Columns.Part(P(x+9,(seam+height)/2,z+5),new(w+7,height-seam+74,55),
                        tint.Lerp(trim,.08f),dip-tilt,finish:map,yaw:(i+1)*Mathf.Pi);
                    batch.Rocks.Part(P(x-13,seam,-41),new(w*.81f,35,35),tint.Lightened(.1f),
                        dip+tilt,finish:map,yaw:i*Mathf.Pi);
                    if (grass || snow)
                        batch.Crowns.Part(P(x-22,seam+8,-39),new(w*.67f,29,34),snow ? Ice : body,
                            dip+tilt,finish:snow ? FinishMap.Ice : FinishMap.Moss);
                    if (lava)
                        batch.Rocks.Part(P(x+25,seam*.42f,-39),new(106,seam+25,34),tint,dip,finish:FinishMap.Fault);
                }
                else if (form==WallForm.Crystals)
                {
                    float length = height+rng.Next(-15,96)+(i==2 ? 86 : 0);
                    float lean = tilt*2+(2-i)*.14f;
                    var center = P(x,length/2-42,z);
                    var crystal = snow ? FinishMap.Ice : FinishMap.Prism;
                    batch.Shards.Part(center,new(rng.Next(102,164),length,58),
                        tint.Lerp(trim,rng.Next(8,53)*.01f),lean,finish:crystal,yaw:i*Mathf.Pi);
                    if (length>H+50)
                    {
                        // A shorter split grows from one side of the cut crown.
                        int side = i%2==0 ? 1 : -1;
                        var fracture = center+new Vector3(side*28,length*.34f,16).Rotated(Vector3.Back,lean);
                        batch.Shards.Part(fracture,new(36,84,24),tint.Lerp(trim,.42f),lean-side*.38f,
                            finish:crystal,yaw:side*.86f);
                    }
                }
                else
                {
                    // Split tilted shelves along one diagonal fault. The upper
                    // mass has slipped downhill, exposing ice or molten seams.
                    float slope = dip*2+tilt;
                    float seam = 105+dip*2*(x-W*.5f)+rng.Next(-12,13);
                    float w = rng.Next(149,203);
                    batch.Rocks.Part(P(x-dip*103,(seam+height)*.5f,z),new(w+48,height-seam+130,65),
                        tint,slope,finish:map,yaw:i*Mathf.Pi);
                    batch.Columns.Part(P(x,seam*.5f-21,-54),new(w,seam+54,49),
                        tint.Darkened(.16f),slope,finish:map,yaw:i*Mathf.Pi);
                    batch.Columns.Part(P(x,seam-11,-39),new(w*.91f,46,37),tint.Lightened(.07f),
                        slope,finish:lava ? FinishMap.Fault : map,yaw:i*Mathf.Pi);
                    batch.Shards.Part(P(x+dip*95,seam+35,-37),new(38,123,29),tint.Lerp(trim,.28f),
                        slope-Mathf.Sign(dip)*1.03f,finish:snow ? FinishMap.Ice : map);
                }
            }
            if (form==WallForm.Ledge)
            {
                for (int i=0;i<5;i++)
                {
                    float y = 12+i*47;
                    float w = W+rng.Next(19,120);
                    float x = W/2+rng.Next(-29,30);
                    float angle = dip*.48f+rng.Next(-3,4)*.01f;
                    batch.Columns.Part(P(x,y,-57),new(w,91,58),stone.Darkened(.09f*(i%3)),angle,
                        finish:map,yaw:i*Mathf.Pi);
                    float u = rng.Next(58,257);
                    batch.Rocks.Part(P(u,y+4+angle*(u-x),-43),new(w*.74f,rng.Next(23,52),39),
                        stone.Lightened(.09f),angle,finish:map,yaw:i*Mathf.Pi);
                }
            }
            // Shorter spurs, scree and local plants carry the slope down
            // onto the track instead of ending at the bounds of the climb.
            for (int side=0;side<2;side++)
            {
                float x = side==0 ? -12 : W+9;
                float rise = rng.Next(67,157);
                batch.Rocks.Part(P(x,rise*.4f,-53),new(117,rise*1.45f,51),stone,.17f*(1-2*side),finish:map);
                Local(side==0 ? Packs[zone].Near : RegionalProp(zone),x,rise-21,-69,.86f);
            }
            for (int i=0;i<10;i++)
            {
                float x = W*i/9+rng.Next(-23,24);
                float tilt = rng.Next(-6,7)*.08f;
                if ((snow || grass) && i%2==0 && form is WallForm.Crags or WallForm.Ledge)
                {
                    float y = H+rng.Next(-9,11);
                    batch.Crowns.Part(P(x,y+7,-53),new(rng.Next(117,163),rng.Next(34,56),61),snow ? Ice : body,
                        tilt*.4f,finish:snow ? FinishMap.Ice : FinishMap.Moss);
                    if (grass) Local(Form.Grass,x,y+7,-39,.38f);
                }
                if (lava || form==WallForm.Crystals || zone==Biome.Abyss)
                    batch.Shards.Part(P(x,rng.Next(0,38),-33),new(32,rng.Next(68,177),24),
                        trim.Lerp(body,.34f),tilt,lit:lava);
                float size = rng.Next(29,95);
                batch.Rocks.Part(P(x,2,-33),new(size+14,size,26),stone,tilt,finish:map);
                if (i%3==1)
                {
                    if (grass || zone==Biome.Underwater)
                        Local(grass ? Form.Fern : Form.Kelp,x,9,-23,.63f);
                    else Local(Packs[zone].Edge,x,5,-33,.34f);
                }
            }
            if (zone==Biome.Underwater) Local(Form.SeaFan,W*.54f,5,-26,1.04f);
            // Leave room for the aloe's broad, twisted leaves behind the board.
            if (zone is Biome.Desert or Biome.SunDunes or Biome.Hills or Biome.Jungle)
                Local(RegionalProp(zone),W*.52f,0,zone==Biome.SunDunes ? -29 : -24,.76f);
        }

        private void Trunk()
        {
            var bark = new Color("82543e").Lerp(body,.24f);
            batch.Limbs.Part(P(W/2,97,-83),new(524,371,105),bark.Darkened(.35f));
            for (int i=0;i<7;i++)
            {
                float x = i*W/6+rng.Next(-11,12);
                float lean = (i-3)*.058f;
                float y = H+rng.Next(-7,65);
                var wood = bark.Darkened(.11f*(i%3));
                batch.Limbs.Part(P(x,y*.43f,-56),new(121,y*1.24f,57),wood,lean*.6f);
                // Flared buttresses curve into the trunk, with the broad
                // end of each taper buried in the soil.
                batch.Limbs.Part(P(x+lean*93,26,-39),new(69,151,36),wood,lean*3);
                batch.Limbs.Part(P(x-lean*33,115,-38),new(47,118,31),wood,lean*.52f);
                if (i is 0 or 6)
                {
                    int side = i==0 ? -1 : 1;
                    var elbow = P(x+side*29,28,-26);
                    batch.Branch(P(x,83,-32),elbow,23,wood);
                    batch.Branch(elbow,P(x+side*66,-5,-26),17,wood);
                    batch.Branch(elbow,P(x+side*25,-6,-21),9,wood.Lightened(.11f));
                }
                batch.Limbs.Part(P(x+lean*114,y-27,-56),new(53,148,46),wood,-lean*6);
                batch.Crowns.Part(P(x+lean*185,y+18,-65),new(172,137,85),body.Lightened(.052f*(i%4)),
                    finish:FinishMap.Canopy);
                Local(Form.Fern,x,0,-28,rng.Next(32,68)*.01f);
                if (i%3==1) continue;
                // Hanging vines are anchored under the crown.
                var start = P(x,y,-26);
                int links = rng.Next(3,10);
                for (int j=0;j<links;j++)
                {
                    var end = start+new Vector3(rng.Next(-8,9),-16,0);
                    batch.Branch(start,end,2,body,FinishMap.Braid);
                    batch.Leaves.Part(end,new(9,rng.Next(12,25),6),body.Lerp(trim,.33f),j%2==0 ? .73f : -.73f);
                    start = end;
                }
            }
        }

        private void Colony(bool reef)
        {
            // The colony grows out of one bank. The illuminated gills follow
            // the shelves, with open areas of bark or reef between clusters.
            var tint = zone switch
            {
                Biome.Wildwood => new Color("e77546"), Biome.Caves => new("44c4cb"),
                Biome.Underwater => new("f18378"), _ => new("c88bea")
            };
            var rock = body.Lerp(_dark,.32f);
            var map = reef ? FinishMap.Reef : zone==Biome.Wildwood ? FinishMap.Bark : FinishMap.Lichen;
            batch.Columns.Part(P(W*.5f,86,-75),new(445,295,81),rock,finish:map);
            float tilt = rng.Next(2)==0 ? .12f : -.12f;
            for (int row=0;row<4;row++)
            {
                float y = 18+row*61;
                float offset = row%2==0 ? 23 : -19;
                batch.Rocks.Part(P(W*.5f+offset,y,-54),new(443-row*14,142,54),rock.Lightened(row*.037f),
                    tilt,finish:map,yaw:row*Mathf.Pi);
                for (int j=0;j<2;j++)
                {
                    float x = j*191+64+offset+rng.Next(-26,28);
                    float h = y+tilt*(x-W*.5f);
                    float size = rng.Next(81,159);
                    for (int k=0;k<3;k++)
                    {
                        float w = size*(1-k*.26f);
                        float u = x+(j==0 ? -1 : 1)*k*23;
                        float v = h+k*14;
                        float lean = tilt*.65f+rng.Next(-7,8)*.01f;
                        var skin = tint.Lerp(body,rng.Next(15,57)*.01f);
                        batch.Crowns.Part(P(u,v,-29),new(w*.97f,11,28),skin.Lightened(.18f),lean,
                            finish:FinishMap.Nacre,lit:!reef);
                        batch.Caps.Part(P(u,v+6,-31),new(w,w*.23f,32),skin,lean,
                            finish:reef ? FinishMap.Polyp : FinishMap.Spore);
                    }
                    if (reef && (row+j)%2==0) Local(Form.Coral,x,h+5,-27,.7f);
                    if (row==3 && zone==Biome.Wildwood) Local(Form.Fern,x,h+14,-42,.76f);
                }
            }
            for (int i=0;i<7;i++)
            {
                float x = W*i/6+rng.Next(-12,13);
                batch.Rocks.Part(P(x,0,-34),new(94,rng.Next(55,114),34),body,tilt,finish:map);
                var plant = reef ? (i%3==0 ? Form.SeaFan : Form.Kelp) :
                    zone==Biome.Wildwood ? Form.Fern : Form.Shards;
                Local(plant,x,7,-28,.6f);
            }
        }

        private void Shrine(bool gate)
        {
            var gold = trim.Darkened(.24f);
            for (int row=0;row<6;row++)
            for (int col=0;col<5;col++)
            {
                float span = gate ? 78 : 96-6*row;
                float stagger = row%2==0 ? 9 : -9;
                Plate(W/2+(col-2)*span+stagger,row*42,-65,span+1,44,67,body.Darkened(.07f*rng.Next(4)),FinishMap.Masonry);
            }
            for (int s=-1;s<=1;s+=2)
            {
                float x = W/2+s*111;
                Plate(x,102,-37,50,256,23,body,FinishMap.Frieze);
                for (int j=0;j<3;j++) Plate(x,H+j*9,-39,64+j*13,10,38,j==1 ? gold : body,FinishMap.Masonry);
                Local(Form.Fern,x,3,-26,.59f);
                Local(Form.Fern,x+26*s,H+10,-37,.46f);
                Local(Form.Rubble,x+68*s,0,-44,.46f);
            }
            if (gate)
            {
                Plate(W/2,87,-33,156,221,9,_dark,FinishMap.Masonry);
                for (int s=-1;s<=1;s+=2)
                    Plate(W/2+s*38,88,-28,73,208,6,body.Darkened(.25f),FinishMap.Frieze);
                Plate(W/2,H,-41,W+92,37,35,body,FinishMap.Frieze);
            }
            else
                for (int j=0;j<5;j++)
                    Plate(W/2,4+10*j,-38,220-25*j,12,37,j==4 ? gold : body,FinishMap.Masonry);
            for (int i=0;i<3;i++)
                batch.Part(P(W/2,127,-28+i*4),new(84-i*31,84-i*31,7),
                    i==1 ? _dark : gold,.785f,finish:FinishMap.Inlay,lit:i==2);
        }

        private void Magazine()
        {
            // Armored drawers on a hoist, with recessed handles, latches
            // and a pair of vertical guides continuing up to the crane bed.
            Plate(W/2,102,-67,W+52,265,61,_dark,FinishMap.Radiator);
            for (int i=0;i<3;i++)
            {
                float y = 27+i*74;
                Plate(W/2,y,-43,W,68,37,body.Lerp(Steel,.75f),FinishMap.Bulkhead);
                Plate(W/2,y,-25,126,31,11,_dark,FinishMap.Carbon);
                Plate(W/2,y+4,-19,98,9,8,_metal);
                for (int s=-1;s<=1;s+=2)
                {
                    float x = W/2+s*112;
                    Plate(x,y,-25,57,17,9,Gold,striped:true);
                    Plate(x+s*35,y,-24,9,53,11,_metal);
                    Plate(x+s*35,y+18,-17,5,10,4,trim,lit:true);
                }
            }
            for (int s=-1;s<=1;s+=2)
            {
                float x = W/2+s*179;
                Plate(x,112,-39,27,268,35,_metal,FinishMap.Panel);
                Plate(x,113,-23,12,234,13,_dark,FinishMap.Radiator);
                Plate(x,184,-19,21,33,11,Gold,FinishMap.Enamel);
                batch.Branch(P(x,179,-49),P(x+s*48,-7,-49),25,_metal,FinishMap.Bulkhead);
            }
            Plate(W/2,H+10,-45,W+98,22,43,body,FinishMap.Bulkhead);
        }

        private void Vessels(WallForm form)
        {
            int count = form==WallForm.Tanks ? 2 : 3;
            float span = (W+28)/count;
            var brass = new Color("bf7647").Lerp(trim,.24f);
            Plate(W/2,H*.45f,-86,W+38,H+36,31,_dark,FinishMap.Radiator);
            for (int i=0;i<count;i++)
            {
                float x = (i+.5f)*span-14;
                float h = H-13;
                void Drum(float y,float width,float height,Color paint,FinishMap map=FinishMap.Panel,float d=70) =>
                    batch.Vessels.Part(P(x,y,-64),new(width,height,d),paint,finish:map);
                Drum(h/2-20,span+3,h+40,body);
                Drum(17,span+8,51,_dark);
                Drum(h-13,span+6,15,_metal,FinishMap.Alloy,76);
                if (form==WallForm.Coils)
                {
                    for (int j=0;j<9;j++) Drum(47+16*j,span+4,10,brass,FinishMap.Copper,81);
                    Plate(x,h,-59,64,43,54,_metal,FinishMap.Radiator);
                    Plate(x,h,-29,39,6,9,trim,lit:true);
                }
                else
                {
                    bool hot = form==WallForm.Kilns;
                    Drum(h,span*.68f,41,_dark,FinishMap.Radiator);
                    for (int j=-2;j<=2;j++)
                    {
                        float u = x+j*span*.11f;
                        Plate(u,112,-36,span*.105f,hot ? 69 : 115,20,_dark,FinishMap.Radiator);
                        if (hot || zone==Biome.Reactor)
                            Plate(u,112,-25,4,hot ? 46 : 96,3,trim,FinishMap.Enamel,lit:true);
                    }
                    Drum(52,span+4,14,brass,FinishMap.Copper,77);
                    Drum(178,span+4,14,trim,FinishMap.Enamel,77);
                }
                if (i>0) Plate(x-span/2,90,-62,15,263,29,_metal,FinishMap.Copper);
            }
            // A common header and maintenance walkway tie the batteries together.
            Plate(W/2,H,-49,W+63,19,56,_metal,FinishMap.Bulkhead);
            Plate(W/2,33,-25,W+59,13,17,_metal,FinishMap.Grate);
            for (int i=0;i<=6;i++)
                Plate(-13+i*(W+26)/6,H+12,-35,9,36,19,_dark,FinishMap.Alloy);
            Plate(W/2,H+27,-34,W+52,7,14,brass,FinishMap.Copper);
            for (int s=-1;s<=1;s+=2)
            {
                float x = W/2+s*(W/2+21);
                batch.Branch(P(x,-16,-44),P(x,149,-44),16,_metal,FinishMap.Copper);
                batch.Branch(P(x,149,-44),P(x-45*s,187,-44),16,_metal,FinishMap.Copper);
                Plate(x,83,-39,31,51,38,_dark,FinishMap.Panel);
                Plate(x,92,-18,18,8,5,trim,lit:true);
                Plate(x,73,-18,17,13,5,brass,striped:true);
            }
        }

        private void Building(WallForm form)
        {
            int rows = form switch { WallForm.Cargo => 3, WallForm.Hotel => 5, WallForm.Solar => 4, _ => 1 };
            int bays = form switch { WallForm.Cargo => 2, WallForm.Solar => 5, WallForm.Bunker => 1, _ => 3 };
            float h = (H+25)/rows, w = (W+28)/bays;
            for (int row=0;row<rows;row++)
            for (int i=0;i<bays;i++)
            {
                float x = (i+.5f)*w-14, y = (row+.5f)*h-21;
                var paint = body.Lerp(trim,rng.NextSingle()*.24f);
                Plate(x,y,-66,w,h,52,_dark,FinishMap.Panel);
                switch (form)
                {
                    case WallForm.Solar:
                        Plate(x,y,-42,w-4,h-4,12,_metal);
                        Plate(x,y,-35,w-10,h-10,4,new("3e61a3"),FinishMap.Solar);
                        if (i==2)
                        {
                            Plate(x,y,-34,17,h,24,_metal,FinishMap.Panel);
                            Plate(x,y,-21,8,19,3,trim,lit:true);
                        }
                        break;
                    case WallForm.Cargo:
                        Plate(x,y,-41,w-5,h-5,26,paint,FinishMap.Bulkhead);
                        for (int k=-3;k<=3;k++) Plate(x+k*17,y,-27,9,h-21,7,paint);
                        Plate(x+w*.31f,y-h*.26f,-22,36,12,4,trim,striped:true);
                        break;
                    case WallForm.Hotel:
                        Plate(x,y,-40,w-3,h-9,18,paint,FinishMap.Panel);
                        for (int j=-2;j<=2;j++)
                            Plate(x+j*18,y,-30,12,21,4,rng.Next(4)==0 ? trim : _dark,FinishMap.Canopy,lit:true);
                        Plate(x,y-h*.4f,-32,w+3,6,22,_metal);
                        break;
                    case WallForm.Bunker:
                        for (int j=0;j<3;j++)
                            Plate(x,30+j*75,-47,w+68-j*33,96,49,paint,FinishMap.Bulkhead);
                        Plate(x,146,-23,w-20,28,8,_dark);
                        for (int j=-4;j<=4;j++)
                        {
                            // Recess the three lamps behind the columns of arrows.
                            bool recess = j%3==0;
                            Plate(x+35*j,146,-18,24,8,3,recess ? trim.Darkened(.66f) : trim,lit:!recess);
                        }
                        break;
                    case WallForm.Shutters:
                        for (int j=0;j<12;j++) Plate(x,6+j*18,-41,w-7,17,16,paint,FinishMap.Panel);
                        Plate(x,40,-31,w-8,15,5,trim,striped:true);
                        break;
                    case WallForm.Radiators:
                        Plate(x,y,-47,w-16,h-24,27,body,FinishMap.Radiator);
                        for (int j=-2;j<=2;j++)
                        {
                            float u = x+j*16;
                            batch.Vessels.Part(P(u,y,-34),new(11,h-79,12),_metal,finish:FinishMap.Copper);
                            Plate(u,184,-25,6,11,6,trim,lit:true);
                        }
                        break;
                }
            }
            if (rows==1)
            {
                for (int i=0;i<=bays;i++) Plate(i*w-14,H/2,-39,17,h,35,_metal,FinishMap.Bulkhead);
                Plate(W/2,H,-53,W+67,21,62,body,FinishMap.Bulkhead);
            }
            if (form==WallForm.Radiators || form==WallForm.Shutters)
            {
                // Feed pipes return from the roof to the service trench.
                for (int j=0;j<2;j++)
                {
                    float x = W+37+18*j, y = H-14+30*j;
                    var copper = trim.Lerp(new Color("b97441"),.62f);
                    batch.Branch(P(x,-34,-50),P(x,y-25,-50),14,copper,FinishMap.Copper);
                    batch.Branch(P(x,y-25,-50),P(x-25,y,-50),14,copper,FinishMap.Copper);
                    batch.Branch(P(x-25,y,-50),P(W-46,y,-50),14,copper,FinishMap.Copper);
                    batch.Branch(P(W-46,y,-50),P(W-46,H-54,-50),14,copper,FinishMap.Copper);
                    for (int k=0;k<3;k++) Plate(x,32+k*64,-50,19,9,19,_metal);
                }
                Local(Form.Pipes,22,H,-62,.67f);
            }
            if (form==WallForm.Hotel)
            {
                Plate(W/2,H+15,-59,W*.71f,37,48,_dark,FinishMap.Panel);
                Plate(W/2,H+22,-33,W*.65f,5,5,trim,lit:true);
                Plate(W/2,H+7,-32,W+16,12,14,_metal,FinishMap.Grate);
                for (int s=-1;s<=1;s+=2)
                {
                    float x = W/2+s*126;
                    for (int n=0;n<2;n++)
                    {
                        float y = H+6+4*n;
                        batch.Branch(P(x-s*82,y,-24),P(x,y,-24),3,ArmorDetails.Brass,FinishMap.Copper);
                        batch.Branch(P(x,y,-24),P(x+s*18,H+29,-38),3,ArmorDetails.Brass,FinishMap.Copper);
                    }
                    Plate(x+s*18,H+24,-43,24,32,28,_metal,FinishMap.Radiator);
                    for (int i=0;i<3;i++) Plate(x-s*(7+i*31),H+8,-24,5,14,7,_dark);
                }
                Local(Form.Marquee,W*.64f,44,-37,1.52f);
            }
        }
    }
}
