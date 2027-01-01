using Godot;

public sealed partial class PlaceholderModels
{
    private readonly Shader _beamShader = GD.Load<Shader>("res://scripts/world/LampBeam.gdshader");
    private readonly CylinderMesh _lampCone = new() { TopRadius = 10, BottomRadius = 43, Height = 88, RadialSegments = 16 };
    private readonly System.Collections.Generic.Dictionary<Color, ShaderMaterial> _beams = new();
    private readonly ShaderMaterial _luminousGlass = new() {
        Shader = GD.Load<Shader>("res://scripts/world/LuminousGlass.gdshader")
    };

    internal void UpdateHighlights(float time)
    {
        _railCap?.SetShaderParameter("clock",time);
        foreach (var beam in _beams.Values) beam.SetShaderParameter("clock",time);
    }

    internal MeshInstance3D LampBeam(Node3D view,Vector3 lamp,Color color,float height=88,float slope=0)
    {
        if (!_beams.TryGetValue(color,out var beam))
        {
            _beams[color] = beam = new ShaderMaterial { Shader = _beamShader };
            beam.SetShaderParameter("tint",color);
        }
        var cone = new MeshInstance3D { Name = "LampBeam", Mesh = _lampCone,
            Position = lamp+Vector3.Down.Rotated(Vector3.Back,slope)*(height*.5f), Rotation = Vector3.Back*slope,
            Scale = new(1,height/88,1), MaterialOverride = beam,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        view.AddChild(cone);
        return cone;
    }
    // The glass shader shares these indices.
    private enum Fixture { Streetlamp, Beacon, DeckStrip, Crystal, Bloom, Lantern }

    private void PlaceLights(Node3D view,LevelTile tile,Scenery batch)
    {
        var rng = new System.Random(TileSeed(tile) ^ 0x73b);
        var region = MissionRoute.Regions[(int)tile.Zone];
        var accent = new Color(region.Accent);
        var metal = new Color(region.Ground).Lerp(Steel,.48f);
        var edges = metal.Lerp(ArmorDetails.Alloy,.4f);
        var facets = new Scenery(finish:FinishMap.Prism);
        var petals = new Scenery(finish:FinishMap.Frond);
        var local = MissionRoute.Habitat(tile.Zone) switch
        {
            Biome.Mountain or Biome.Caves or Biome.Asteroid => Fixture.Crystal,
            Biome.Underwater or Biome.Jungle => Fixture.Bloom,
            Biome.Ruins or Biome.Desert or Biome.Barrens => Fixture.Lantern,
            _ => Fixture.Streetlamp
        };
        for (int slot=0;slot<4;slot++)
        {
            float x = 160+slot*320+rng.Next(-52,53);
            float ground = tile.GetGroundYAt(x);
            float left = tile.GetGroundYAt(x-24), right = tile.GetGroundYAt(x+24);
            if (ground == -1 || left == -1 || right == -1 || Mathf.Abs(right-left)>34) continue;
            var kind = slot switch
            {
                0 => Fixture.Beacon, 1 => local, 2 => Fixture.DeckStrip,
                _ => rng.Next(2)==0 ? Fixture.Streetlamp : local
            };
            if (tile.Downhill || tile.Transition || tile.CrossingHint.Length>0 || tile.Event != RideEvent.None)
                kind = Fixture.DeckStrip;
            var foot = new Vector3(tile.Position.X+x,-tile.Position.Y-ground,-27);
            float slope = Mathf.Atan2(left-right,48);
            var mount = new Basis(Vector3.Back,slope);
            float lean = (kind==Fixture.Streetlamp ? 100 : 72)*mount.Y.X;
            if (kind!=Fixture.DeckStrip && !_deckProps.Reserve(foot.X,24+Mathf.Max(0,-lean),
                (kind==Fixture.Streetlamp ? 41 : 24)+Mathf.Max(0,lean)))
                continue;
            Vector3 At(float dx,float y,float z) => foot+mount*new Vector3(dx,y,z);
            void Part(float dx,float y,float z,float w,float h,float depth,Color c,float angle=0,FinishMap? finish=null)
                => batch.Part(At(dx,y,z),new(w,h,depth),c,slope+angle,finish:finish);
            void Lens(Vector3 at,Vector3 size,Color tint,float angle=0,Mesh shape=null)
            {
                var glass = Cowl(view,at,size,tint,slope+angle,profile:shape ?? Casting);
                glass.MaterialOverride = _luminousGlass;
                glass.SetInstanceShaderParameter("glass_tint",tint.SrgbToLinear());
                glass.SetInstanceShaderParameter("fixture",(int)kind);
                glass.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                glass.SetMeta("fixture",kind.ToString());
            }

            switch (kind)
            {
                case Fixture.Streetlamp:
                    var white = tile.Zone==Biome.Industrial ? new Color("ffb46d") : accent.Lerp(Ice,.36f);
                    Part(0,5,0,14,18,12,Ink);
                    Part(0,47,0,5,96,6,metal,finish:FinishMap.Alloy);
                    Part(-1,44,3,1.7f,64,2,Ink);
                    Part(9,83,0,4,28,5,metal,-.72f);
                    Part(15,94,0,36,4,8,metal);
                    Part(25,91,4,28,7,18,Ink);
                    Part(25,95,4,21,3,15,metal);
                    Part(0,64,0,8,6,9,Ink);
                    Part(3,56,0,2.4f,58,4,ArmorDetails.Brass.Darkened(.33f),finish:FinishMap.Copper);
                    Part(0,64,0,4,4,10,edges,.785f);
                    Part(0,93,0,7,8,10,Ink);
                    Part(0,93,0,3,3,11,edges,.785f);
                    Part(0,24,0,10,14,9,Ink);
                    Part(0,24,0,7,10,10,metal,finish:FinishMap.Radiator);
                    for (int i=0;i<3;i++) Part(0,35+i*21,0,10,3,9,edges);
                    Part(25,96,4,18,4,14,Ink,finish:FinishMap.Radiator);
                    Part(25,91,13,19,4,2,metal,finish:FinishMap.Radiator);
                    Part(0,5,6,10,8,2,metal,finish:FinishMap.Panel);
                    Part(0,5,7,5,5,2,Ink,.785f);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(25+s*13,89,4,3.6f,10,20,metal,s*.16f);
                        Part(25+s*13,90,14,2.4f,2.4f,2,Ink,.785f);
                        Part(25+s*13,90,15,1.2f,1.2f,1,edges,.785f);
                        Part(s*6,5,0,3,11,10,metal,-s*.32f);
                    }
                    // The return cable follows the brace under the arm.
                    batch.Branch(At(3,79,-3),At(10,77,-3),1.6f,Ink,FinishMap.Carbon);
                    batch.Branch(At(10,77,-3),At(16,90,-3),1.6f,Ink,FinishMap.Carbon);
                    Part(0,12,0,15,5,13,metal);
                    Lens(At(25,87,5),new(23,4,18),white);
                    LampBeam(view,At(25,87,12),white,slope:slope);
                    Halo(view,white,82,48).Position = At(25,87,10);
                    _lighting.Register(At(25,78,45),white,
                        tile.Zone==Biome.Industrial ? 149 : 169,tile.Zone==Biome.Industrial ? 10.4f : 8.5f);
                    break;
                case Fixture.Beacon:
                    Part(0,3,0,26,10,17,Ink,finish:FinishMap.Bulkhead);
                    Part(0,9,0,18,7,14,metal);
                    Part(0,13,0,21,4,17,metal);
                    Part(0,15,0,15,1.6f,15,Ink);
                    Part(0,30,0,29,5,21,Ink,finish:FinishMap.Carbon);
                    Part(0,31,10,23,2,2,ArmorDetails.Brass,finish:FinishMap.Copper);
                    Part(0,7,9,12,6,2,Ink);
                    Part(0,7,10,10,4,1.5f,metal.Darkened(.25f),finish:FinishMap.Radiator);
                    Part(0,34,0,19,5,17,metal);
                    Part(0,37,0,12,3,13,edges);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(s*10,33,0,10,4,18,metal,-s*.49f);
                        Part(s*9,22,0,3,16,12,Ink,s*.19f);
                        Part(s*5.5f,22,6,1.6f,16,3,edges);
                        Part(s*9,13,8,4,6,2,Ink);
                        Part(s*9,13,9,2.5f,2.5f,2,edges,.785f);
                        Part(s*10,5,8,3,3,3,edges,.785f);
                        Part(s*10,5,10,1.3f,1.3f,1,Ink,.785f);
                        Part(s*12,30,10,4,5,3,metal);
                        Part(s*12,30,12,2,2,1,Ink,.785f);
                    }
                    Part(0,22,7,18,1.3f,2,Ink);
                    Lens(At(0,22,0),new(12,11,12),accent,0,Collar);
                    Halo(view,accent,42,34).Position = At(0,22,8);
                    _lighting.Register(At(0,13,25),accent,57,6f,.14f);
                    break;
                case Fixture.DeckStrip:
                    // Give the striped takeoff and cyan landing markers a
                    // clear run. A split deck carries its lamp below the rider.
                    if (tile.CrossingHint.Length > 0 &&
                        (tile.GetGroundYAt(x-71)==-1 || tile.GetGroundYAt(x+90)==-1)) continue;
                    if (!_frontLip.Reserve(foot.X,19,19)) continue;
                    if (tile.HasNode("UpperPlatform")) foot.Y = -tile.Position.Y-tile.LeftGroundY;
                    var socket = new Vector3(foot.X,foot.Y-7,36);
                    batch.Part(socket,new(36,7,8),Ink,slope,finish:FinishMap.Carbon);
                    var axis = new Vector3(Mathf.Cos(slope),Mathf.Sin(slope),0);
                    for (int s=-1;s<=1;s+=2)
                    {
                        batch.Part(socket+axis*(s*16),new(4,8,10),edges,slope);
                        batch.Part(socket+axis*(s*16),new(2.6f,2.6f,11),Ink,slope+.785f);
                        batch.Part(socket+axis*(s*16),new(1.4f,1.4f,12),metal,slope+.785f);
                        batch.Part(socket+mount*new Vector3(0,s*2.5f,4),new(29,1,1),metal,slope);
                        batch.Part(socket+mount*new Vector3(s*10,0,4.8f),new(1,5,1),Ink,slope);
                    }
                    Lens(socket,new(28,3,9),accent);
                    _lighting.Register(socket+Vector3.Back*14,accent,98,4.6f);
                    break;
                case Fixture.Crystal:
                {
                    // Leave site selection on its own seed. Limit the lean of
                    // the two side crystals to the fixture's 24 px reservation.
                    var growth = SiteRandom(foot,(int)kind);
                    float tilt = growth.NextSingle()*.32f-.16f;
                    var stone = metal.Darkened(.54f);
                    batch.Rocks.Part(At(0,3,0),new(32,17,17),stone,slope+tilt);
                    for (int j=-1;j<=1;j++)
                    {
                        float h = j==0 ? growth.Next(34,45) : growth.Next(18,32);
                        float angle = j==0 ? tilt : -j*(.21f+.22f*growth.NextSingle());
                        var up = mount*new Vector3(-Mathf.Sin(angle),Mathf.Cos(angle),0);
                        var start = At(j*4.3f,6,j==0 ? 0 : 2);
                        var center = start+up*h*.5f;
                        float width = j==0 ? 11 : 7+growth.NextSingle()*3;
                        var tint = accent.Darkened(j==0 ? .05f : .17f+.13f*growth.NextSingle());
                        Lens(center,new(width,h,10),tint,angle,Quartz);
                        facets.Part(start+up*(h*.24f)+mount*new Vector3(3,0,-5),new(6,h*.47f,6),
                            tint.Darkened(.71f),slope+angle-.23f);
                        facets.Part(start+mount*new Vector3(j*4,4,7),new(5,growth.Next(7,15),4),
                            tint.Darkened(.72f),slope-j*.45f);
                        batch.Rocks.Part(At(j*10,4,5.5f),new(14,13-j*2,8),stone.Lightened(.06f),
                            slope+j*.46f,yaw:j*1.3f);
                        facets.Part(At(j*6-2,7,8),new(3,8+j,3),tint.Darkened(.63f),slope+.24f);
                    }
                    Halo(view,accent,58,70).Position = At(0,27,3);
                    _lighting.Register(At(0,29,34),accent,127,5.8f,.1f);
                    break;
                }
                case Fixture.Bloom:
                {
                    var growth = SiteRandom(foot,(int)kind);
                    var leaf = metal.Lerp(accent,.18f).Darkened(.16f);
                    float stemLean = growth.NextSingle()*6-3;
                    for (int j=-1;j<=1;j++)
                    {
                        float h = j==0 ? growth.Next(53,64) : growth.Next(26,44);
                        float tip = j==0 ? stemLean : j*(10+growth.NextSingle()*1.6f);
                        var bud = At(tip,h,j==0 ? -2 : 1);
                        var elbow = At(tip*.75f-stemLean*.67f,h*.48f,0);
                        batch.Branch(At(j*2,-4,0),elbow,3.7f,metal.Darkened(.23f),FinishMap.Leaf);
                        batch.Branch(elbow,bud,2.6f,leaf,FinishMap.Leaf);
                        petals.Part(bud,new(13,10,11),metal,slope);
                        var baseLeaf = elbow.Lerp(foot,.45f);
                        for (int s=-1;s<=1;s+=2)
                        {
                            float angle = -s*(.41f+.35f*growth.NextSingle());
                            var outer = leaf.Lerp(accent,.19f+.25f*growth.NextSingle());
                            petals.Part(bud+mount*new Vector3(s*4,2,1),new(7,growth.Next(14,19),6),
                                outer.Lerp(Gold,.34f),slope+angle,finish:FinishMap.Membrane);
                            petals.Part(bud+mount*new Vector3(s*4,-1,6),new(6,12,4),metal,slope+angle*.91f);
                            petals.Part(bud+mount*new Vector3(s*5,-3,4),new(4,11,4),accent.Darkened(.32f),slope+Mathf.Pi+s*1.26f);
                            petals.Part(elbow+mount*new Vector3(s*4,2,1),new(6,growth.Next(14,19),5),leaf,slope-s*.85f);
                            petals.Part(baseLeaf+mount*new Vector3(s*5,2,3),new(6,growth.Next(12,19),6),metal,slope-s*1.1f);
                            var anther = bud+mount*new Vector3(s*(2+growth.NextSingle()*2),growth.Next(12,16),2);
                            batch.Branch(bud+mount*new Vector3(s,7,2),anther,1,leaf,FinishMap.Leaf);
                            batch.Part(anther,new(1.75f,2.5f,2),accent.Lerp(Gold,.47f),slope-s*.62f,lit:true);
                            petals.Part(elbow.Lerp(bud,.6f)+mount*new Vector3(s*3,2,1),new(4,11,4),
                                leaf.Lightened(.07f),slope-s*.74f);
                        }
                        Lens(bud+mount*new Vector3(0,5,3),new(10,j==0 ? 13 : 10,9),accent,-.17f*j,_crown);
                        Halo(view,accent,37,37).Position = bud+mount*new Vector3(0,6,7);
                    }
                    _lighting.Register(At(0,41,35),accent,132,6.2f,.18f);
                    break;
                }
                case Fixture.Lantern:
                    Part(0,14,0,17,36,17,metal.Darkened(.21f),finish:FinishMap.Masonry);
                    Part(0,17,9,13,14,1.5f,Ink,finish:FinishMap.Frieze);
                    Part(0,17,10,8,8,1.5f,ArmorDetails.Brass,.785f,FinishMap.Copper);
                    Part(0,30,0,26,6,23,Ink);
                    Part(0,55,0,23,6,21,metal.Darkened(.26f),finish:FinishMap.Masonry);
                    Part(0,60,0,13,5,12,Ink);
                    Part(0,52,0,30,3,25,Ink);
                    Part(0,54,0,28,1.5f,25,ArmorDetails.Brass.Darkened(.34f));
                    Part(0,30,0,23,1.5f,24,ArmorDetails.Brass.Darkened(.34f));
                    Part(0,63,0,7,7,8,Ink,.785f);
                    Part(0,63,0,4,4,9,accent,.785f);
                    Part(0,27,0,23,2,20,edges);
                    Part(0,5,0,24,10,20,Ink);
                    Part(0,17,11,6,6,1.5f,Ink,.785f);
                    Part(0,17,12,3,3,1,accent,.785f);
                    for (int j=-1;j<=1;j+=2)
                    {
                        Part(j*9,42,0,3,21,13,Ink);
                        Part(j*8,57,0,4,14,20,metal.Darkened(.2f),j*.96f,FinishMap.Masonry);
                        Part(j*13,53,0,4,8,17,Ink,-j*.39f);
                        Part(j*14,56,0,3,3,18,ArmorDetails.Brass,.785f);
                        Part(j*10,30,12,5,5,2,Ink,.785f);
                        Part(j*10,30,13,2.6f,2.6f,1,edges,.785f);
                        Part(j*11,42,0,2,14,9,ArmorDetails.Brass);
                        for (int s=-1;s<=1;s+=2)
                            Part(j*11,42+s*8,0,2,7,10,metal,-j*s*.54f);
                        Part(j*11,42,0,4,4,14,Ink,.785f);
                        Part(j*11,42,0,2,2,15,accent,.785f);
                    }
                    Lens(At(0,42,0),new(13,20,12),accent,0,Vessel);
                    Halo(view,accent,60,66).Position = At(0,42,9);
                    _lighting.Register(At(0,42,36),accent,135,6.7f,.07f);
                    break;
            }
        }
        facets.Attach(view,Quartz,"CrystalTips",castShadow:true);
        petals.Attach(view,Leaf,"BloomPetals",castShadow:true);
    }
}
