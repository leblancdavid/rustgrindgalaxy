using Godot;

public sealed partial class PlaceholderModels
{
    private readonly Shader _beamShader = GD.Load<Shader>("res://scripts/world/LampBeam.gdshader");
    private readonly CylinderMesh _cone = new() { TopRadius = 10, BottomRadius = 43, Height = 88, RadialSegments = 16 };
    private readonly System.Collections.Generic.Dictionary<Color, ShaderMaterial> _beams = new();
    private readonly ShaderMaterial _luminousGlass = new() {
        Shader = GD.Load<Shader>("res://scripts/world/LuminousGlass.gdshader")
    };

    internal void UpdateHighlights(float time)
    {
        _railCap?.SetShaderParameter("clock",time);
        foreach (var beam in _beams.Values) beam.SetShaderParameter("clock",time);
    }

    internal MeshInstance3D LampBeam(Node3D view,Vector3 lamp,Color color,float height=88)
    {
        if (!_beams.TryGetValue(color,out var beam))
        {
            _beams[color] = beam = new ShaderMaterial { Shader = _beamShader };
            beam.SetShaderParameter("tint",color);
        }
        var cone = new MeshInstance3D { Name = "LampBeam", Mesh = _cone,
            Position = lamp+Vector3.Down*(height*.5f), Scale = new(1,height/88,1), MaterialOverride = beam,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        view.AddChild(cone);
        return cone;
    }
    private enum Fixture { Streetlamp, Beacon, DeckStrip, Crystal, Bloom, Lantern }

    private void PlaceLights(Node3D view,LevelTile tile,Scenery batch)
    {
        var rng = new System.Random(TileSeed(tile) ^ 0x73b);
        var region = MissionRoute.Regions[(int)tile.Zone];
        var accent = new Color(region.Accent);
        var metal = new Color(region.Ground).Lerp(Steel,.48f);
        var edges = metal.Lerp(ArmorDetails.Alloy,.4f);
        var facets = new Scenery(finish:FinishMap.Crystal);
        var petals = new Scenery(finish:FinishMap.Leaf);
        var local = tile.Zone switch
        {
            Biome.Mountain or Biome.Caves => Fixture.Crystal,
            Biome.Underwater or Biome.Jungle => Fixture.Bloom,
            Biome.Ruins or Biome.Desert => Fixture.Lantern,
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
            if (kind!=Fixture.DeckStrip && !_deckProps.Reserve(foot.X,24,kind==Fixture.Streetlamp ? 41 : 24))
                continue;
            void Part(float dx,float y,float z,float w,float h,float depth,Color c,float angle=0)
                => batch.Part(foot+new Vector3(dx,y,z),new(w,h,depth),c,angle);
            void Lens(Vector3 at,Vector3 size,Color tint,float angle=0,Mesh shape=null)
            {
                var glass = Hull(view,at,size,tint,angle);
                if (shape!=null) glass.Mesh = shape;
                glass.MaterialOverride = _lighting.Lens(tint);
                if (shape!=null)
                {
                    glass.MaterialOverride = _luminousGlass;
                    glass.SetInstanceShaderParameter("glass_tint",tint.SrgbToLinear());
                }
                glass.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                glass.SetMeta("fixture",kind.ToString());
            }

            switch (kind)
            {
                case Fixture.Streetlamp:
                    var white = accent.Lerp(Ice,.36f);
                    Part(0,5,0,14,18,12,Ink);
                    Part(0,47,0,5,96,6,metal);
                    Part(9,83,0,4,28,5,metal,-.72f);
                    Part(15,94,0,36,4,8,metal);
                    Part(25,91,4,28,7,18,Ink);
                    Part(25,95,4,21,3,15,metal);
                    Part(0,64,3,8,5,7,Ink);
                    Part(-3,48,2,1.6f,68,3,edges);
                    Part(3,56,2,1.3f,58,2,Ink);
                    Part(3,57,3,1,55,1,ArmorDetails.Brass);
                    Part(0,64,7,4,4,2,edges,.785f);
                    Part(0,64,8,2,2,2,Ink,.785f);
                    Part(0,93,5,6,8,4,Ink);
                    Part(0,93,7,3,3,2,edges,.785f);
                    Part(9,83,4,1.3f,23,2,edges,-.72f);
                    Part(25,92,14,21,2,2,metal);
                    Part(0,24,0,10,14,9,Ink);
                    Part(0,24,5,7,10,2,metal);
                    Part(0,26,7,4,1,1,accent);
                    for (int i=0;i<4;i++) Part(0,35+i*14,0,10,2,9,edges);
                    for (int i=-2;i<=2;i++) Part(25+i*4,97,4,2,5,12,Ink);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(25+s*13,89,8,3,10,12,edges,s*.16f);
                        Part(25+s*9,88,15,1,6,2,Ink);
                    }
                    for (int i=0;i<3;i++)
                    {
                        Part(0,9+i*5,7,10,2,2,metal,-.27f);
                        Part(0,21+i*1.5f,7,4,.7f,1,Ink);
                    }
                    Lens(foot+new Vector3(25,88,13),new(23,4,4),white);
                    LampBeam(view,foot+new Vector3(25,87,12),white);
                    Halo(view,white,82,48).Position = foot+new Vector3(25,87,10);
                    _lighting.Register(foot+new Vector3(25,78,45),white,169,8.5f);
                    break;
                case Fixture.Beacon:
                    Part(0,10,0,12,28,10,Ink);
                    Part(0,29,0,16,5,13,metal);
                    Part(0,15,2,17,3,13,metal);
                    Part(0,8,6,6,3,2,accent);
                    Part(0,32,0,9,3,8,Ink);
                    Part(0,31,1,12,2,10,edges);
                    Part(0,29,7,12,2,1,Ink);
                    for (int i=-2;i<=2;i++) Part(i*2,29,8,1,1.5f,1,edges,-.34f);
                    Part(0,16,9,14,1.2f,2,edges);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(s*6,22,6,2,12,3,edges);
                        Part(s*5,6,4,2,14,5,metal);
                        Part(s*7,22,6,2,6,4,Ink);
                        Part(s*6,22,10,2,2,2,edges,.785f);
                    }
                    Part(0,22,9,15,1,2,Ink);
                    Lens(foot+new Vector3(0,22,3),new(12,11,10),accent,0,_drum);
                    Halo(view,accent,42,34).Position = foot+new Vector3(0,22,8);
                    _lighting.Register(foot+new Vector3(0,23,33),accent,90,4.5f,.14f);
                    break;
                case Fixture.DeckStrip:
                    // Give the striped takeoff and cyan landing markers a
                    // clear run. A split deck carries its lamp below the rider.
                    if (tile.CrossingHint.Length > 0 &&
                        (tile.GetGroundYAt(x-71)==-1 || tile.GetGroundYAt(x+90)==-1)) continue;
                    if (!_frontLip.Reserve(foot.X,19,19)) continue;
                    if (tile.HasNode("UpperPlatform")) foot.Y = -tile.Position.Y-tile.LeftGroundY;
                    float slope = Mathf.Atan2(left-right,48);
                    var socket = new Vector3(foot.X,foot.Y-7,36);
                    batch.Part(socket,new(36,7,7),Ink,slope);
                    var axis = new Vector3(Mathf.Cos(slope),Mathf.Sin(slope),0);
                    for (int s=-1;s<=1;s+=2)
                    {
                        batch.Part(socket+axis*(s*16),new(4,8,10),edges,slope);
                        batch.Part(socket+axis*(s*9)+Vector3.Back*5,new(1.4f,5,2),Ink,slope);
                        batch.Part(socket+axis*(s*16)+Vector3.Back*5,new(2.6f,2.6f,1),Ink,slope+.785f);
                        batch.Part(socket+axis*(s*16)+Vector3.Back*6,new(1.2f,1.2f,1),edges,slope+.785f);
                        batch.Part(socket+axis*(s*11)+Vector3.Back*5,new(.6f,4,1),metal,slope);
                    }
                    Lens(socket+Vector3.Back*4,new(28,3,2),accent,slope);
                    _lighting.Register(socket+Vector3.Back*14,accent,98,4.6f);
                    break;
                case Fixture.Crystal:
                {
                    // Leave site selection on its own seed. Limit the lean of
                    // the two side crystals to the fixture's 24 px reservation.
                    var growth = SiteRandom(foot,(int)kind);
                    float tilt = growth.NextSingle()*.32f-.16f;
                    Part(0,4,0,29,14,18,metal,tilt);
                    for (int j=-1;j<=1;j++)
                    {
                        float h = j==0 ? growth.Next(34,45) : growth.Next(18,32);
                        float angle = j==0 ? tilt : -j*(.21f+.22f*growth.NextSingle());
                        var up = new Vector3(-Mathf.Sin(angle),Mathf.Cos(angle),0);
                        var start = foot+new Vector3(j*4.3f,6,j==0 ? 0 : 2);
                        var center = start+up*h*.5f;
                        float width = j==0 ? 11 : 7+growth.NextSingle()*3;
                        var prism = Hull(view,center,new(width,h,10),accent,angle);
                        prism.Mesh = Quartz;
                        prism.MaterialOverride = _luminousGlass;
                        var tint = accent.Darkened(j==0 ? .05f : .17f+.13f*growth.NextSingle());
                        prism.SetInstanceShaderParameter("glass_tint",tint.SrgbToLinear());
                        facets.Part(start+up*(h*.24f)+new Vector3(3,0,6),new(6,h*.47f,6),
                            tint.Darkened(.38f),angle-.23f);
                        facets.Part(start+new Vector3(j*4,4,12),new(4,growth.Next(7,15),4),tint,-j*.45f);
                        Lens(center-up*(h*.12f)+new Vector3(-1,0,4),new(1.4f,h*.53f,2),accent,angle);
                        Part(j*8,7,7,11,11-j*2,9,metal.Lightened(.1f),j*.46f);
                    }
                    Halo(view,accent,58,70).Position = foot+new Vector3(0,27,3);
                    _lighting.Register(foot+new Vector3(0,29,34),accent,127,5.8f,.1f);
                    break;
                }
                case Fixture.Bloom:
                {
                    var growth = SiteRandom(foot,(int)kind);
                    var leaf = metal.Lerp(accent,.26f);
                    float lean = growth.NextSingle()*6-3;
                    for (int j=-1;j<=1;j++)
                    {
                        float h = j==0 ? growth.Next(53,64) : growth.Next(26,44);
                        float tip = j==0 ? lean : j*(10+growth.NextSingle()*1.6f);
                        var bud = foot+new Vector3(tip,h,j==0 ? -2 : 1);
                        var elbow = foot+new Vector3(tip*.75f-lean*.67f,h*.48f,0);
                        batch.Branch(foot+new Vector3(j*2,-4,0),elbow,4,metal,FinishMap.Leaf);
                        batch.Branch(elbow,bud,2.8f,leaf,FinishMap.Leaf);
                        petals.Part(bud,new(13,10,11),metal);
                        var baseLeaf = elbow.Lerp(foot,.45f);
                        for (int s=-1;s<=1;s+=2)
                        {
                            float angle = -s*(.41f+.35f*growth.NextSingle());
                            var outer = leaf.Lerp(accent,.19f+.25f*growth.NextSingle());
                            petals.Part(bud+new Vector3(s*4,2,1),new(6,growth.Next(14,19),6),outer,angle,finish:FinishMap.Membrane);
                            petals.Part(bud+new Vector3(s*4,0,6),new(6,13,4),metal,angle*.72f);
                            petals.Part(bud+new Vector3(s*5,-3,4),new(4,11,4),accent.Darkened(.32f),Mathf.Pi+s*1.26f);
                            petals.Part(elbow+new Vector3(s*4,2,1),new(6,growth.Next(14,19),5),leaf,-s*.85f);
                            petals.Part(baseLeaf+new Vector3(s*5,2,3),new(6,growth.Next(12,19),6),metal,-s*1.1f);
                            var anther = bud+new Vector3(s*(2+growth.NextSingle()*2),growth.Next(12,16),2);
                            batch.Branch(bud+new Vector3(s,7,2),anther,1,leaf,FinishMap.Leaf);
                            batch.Part(anther,new(2,2,2),accent,.785f);
                        }
                        Lens(bud+new Vector3(0,5,3),new(10,j==0 ? 13 : 10,9),accent,-.17f*j,_crown);
                        Halo(view,accent,37,37).Position = bud+new Vector3(0,6,7);
                    }
                    _lighting.Register(foot+new Vector3(0,41,35),accent,132,6.2f,.18f);
                    break;
                }
                case Fixture.Lantern:
                    Part(0,14,0,17,36,17,metal);
                    Part(0,30,0,26,6,23,Ink);
                    Part(0,55,0,23,6,21,metal);
                    Part(0,60,0,13,5,12,Ink);
                    Part(0,52,0,30,3,25,Ink);
                    Part(0,54,12,28,1.5f,2,ArmorDetails.Brass);
                    Part(0,30,12,23,1.5f,2,ArmorDetails.Brass);
                    Part(0,63,0,7,7,8,Ink,.785f);
                    Part(0,63,4,4,4,2,accent,.785f);
                    Part(0,27,0,23,2,20,edges);
                    Part(0,5,0,24,10,20,Ink);
                    Part(0,17,9,7,7,2,Ink,.785f);
                    Part(0,17,10,4,4,2,accent,.785f);
                    for (int j=-1;j<=1;j+=2)
                    {
                        Part(j*9,42,5,3,21,4,Ink);
                        Part(j*9,42,8,1,18,1,edges);
                        Part(0,42+j*5,8,20,1.5f,2,metal);
                        Part(j*8,57,1,4,14,20,metal,j*.96f);
                        Part(j*8,57,11,1.5f,12,2,edges,j*.96f);
                        Part(j*11,42,6,1,12,1,ArmorDetails.Brass);
                        for (int s=-1;s<=1;s+=2)
                            Part(j*11,42+s*8,6,2,7,3,metal,-j*s*.54f);
                        Part(j*11,42,8,4,4,2,Ink,.785f);
                        Part(j*11,42,9,2,2,2,accent,.785f);
                    }
                    Lens(foot+new Vector3(0,42,0),new(13,20,12),accent,0,_drum);
                    Halo(view,accent,60,66).Position = foot+new Vector3(0,42,9);
                    _lighting.Register(foot+new Vector3(0,42,36),accent,135,6.7f,.07f);
                    break;
            }
        }
        facets.Attach(view,Quartz,"CrystalTips",castShadow:true);
        petals.Attach(view,Leaf,"BloomPetals",castShadow:true);
    }
}
