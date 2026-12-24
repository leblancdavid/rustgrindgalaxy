using Godot;

public sealed partial class PlaceholderModels
{
    private readonly Shader _beamShader = GD.Load<Shader>("res://scripts/world/LampBeam.gdshader");
    private readonly CylinderMesh _cone = new() { TopRadius = 10, BottomRadius = 43, Height = 88, RadialSegments = 16 };
    private readonly System.Collections.Generic.Dictionary<Color, ShaderMaterial> _beams = new();
    private readonly ShaderMaterial _luminousGlass = new() {
        Shader = GD.Load<Shader>("res://scripts/world/LuminousGlass.gdshader")
    };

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
        var facets = new Scenery();
        var petals = new Scenery();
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
                    Part(0,24,0,10,14,9,Ink);
                    Part(0,24,5,7,10,2,metal);
                    Part(0,26,7,4,1,1,accent);
                    for (int i=0;i<4;i++) Part(0,35+i*14,0,8,2,8,edges);
                    for (int i=-2;i<=2;i++) Part(25+i*4,97,4,2,5,12,Ink);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(25+s*13,89,8,3,10,12,edges,s*.16f);
                        Part(25+s*9,88,15,1,6,2,Ink);
                    }
                    for (int i=0;i<3;i++) Part(0,9+i*5,7,10,2,2,metal,-.27f);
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
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(s*6,22,6,2,12,3,edges);
                        Part(s*5,6,4,2,14,5,metal);
                    }
                    Part(0,22,9,15,1,2,Ink);
                    Lens(foot+new Vector3(0,22,3),new(12,11,10),accent,0,_drum);
                    Halo(view,accent,42,34).Position = foot+new Vector3(0,22,8);
                    _lighting.Register(foot+new Vector3(0,23,33),accent,90,4.5f,.14f);
                    break;
                case Fixture.DeckStrip:
                    float slope = Mathf.Atan2(left-right,48);
                    var socket = new Vector3(foot.X,foot.Y-7,36);
                    batch.Part(socket,new(36,7,7),Ink,slope);
                    var axis = new Vector3(Mathf.Cos(slope),Mathf.Sin(slope),0);
                    for (int s=-1;s<=1;s+=2)
                    {
                        batch.Part(socket+axis*(s*16),new(4,8,10),edges,slope);
                        batch.Part(socket+axis*(s*9)+Vector3.Back*5,new(1.4f,5,2),Ink,slope);
                    }
                    Lens(socket+Vector3.Back*4,new(28,3,2),accent,slope);
                    _lighting.Register(socket+Vector3.Back*14,accent,98,4.6f);
                    break;
                case Fixture.Crystal:
                    Part(0,4,0,29,14,18,metal,.12f);
                    for (int j=-1;j<=1;j++)
                    {
                        float h = j==0 ? 40 : 24+j*4;
                        float angle = -j*.42f+.07f;
                        var up = new Vector3(-Mathf.Sin(angle),Mathf.Cos(angle),0);
                        var start = foot+new Vector3(j*5,6,1);
                        var center = start+up*h*.38f;
                        var prism = Hull(view,center,new(10,h*.76f,9),accent,angle);
                        prism.MaterialOverride = _luminousGlass;
                        prism.SetInstanceShaderParameter("glass_tint",accent.SrgbToLinear());
                        facets.Part(start+up*h*.85f,new(10,h*.29f,9),accent.Darkened(.45f),angle);
                        Lens(center+new Vector3(-1,0,4),new(2,h*.69f,2),accent,angle);
                        Part(j*8,7,7,11,11-j*2,9,metal.Lightened(.1f),j*.46f);
                    }
                    Halo(view,accent,58,70).Position = foot+new Vector3(0,27,3);
                    _lighting.Register(foot+new Vector3(0,29,34),accent,127,5.8f,.1f);
                    break;
                case Fixture.Bloom:
                    for (int j=-1;j<=1;j++)
                    {
                        float h = j==0 ? 60 : 33+j*6;
                        Part(j*6,h/2-2,0,4,h+6,5,metal,-j*.36f);
                        var bud = foot+new Vector3(j*12,h,0);
                        var leaf = metal.Lerp(accent,.26f);
                        petals.Part(bud,new(15,10,11),Ink);
                        for (int s=-1;s<=1;s+=2)
                        {
                            petals.Part(bud+new Vector3(s*7,2,1),new(5,15,6),leaf,-s*.7f);
                            petals.Part(bud+new Vector3(s*4,0,6),new(5,10,4),metal,-s*.46f);
                            petals.Part(foot+new Vector3(j*8+s*5,h*.52f,1),new(5,17,5),leaf,-s*.85f);
                        }
                        Lens(bud+new Vector3(0,5,3),new(11,11,9),accent,.17f*j,_crown);
                        Halo(view,accent,37,37).Position = bud+new Vector3(0,6,7);
                    }
                    _lighting.Register(foot+new Vector3(0,41,35),accent,132,6.2f,.18f);
                    break;
                case Fixture.Lantern:
                    Part(0,14,0,17,36,17,metal);
                    Part(0,30,0,26,6,23,Ink);
                    Part(0,55,0,23,6,21,metal);
                    Part(0,60,0,13,5,12,Ink);
                    Part(0,52,0,30,3,25,Ink);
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
                    }
                    Lens(foot+new Vector3(0,42,0),new(13,20,12),accent,0,_drum);
                    Halo(view,accent,60,66).Position = foot+new Vector3(0,42,9);
                    _lighting.Register(foot+new Vector3(0,42,36),accent,135,6.7f,.07f);
                    break;
            }
        }
        facets.Attach(view,_spire,"CrystalTips");
        petals.Attach(view,_crown,"BloomPetals");
    }
}
