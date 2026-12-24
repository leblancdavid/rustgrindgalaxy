using Godot;

public sealed partial class PlaceholderModels
{
    private readonly Shader _beamShader = GD.Load<Shader>("res://scripts/world/LampBeam.gdshader");
    private readonly CylinderMesh _cone = new() { TopRadius = 10, BottomRadius = 43, Height = 88, RadialSegments = 16 };
    private readonly System.Collections.Generic.Dictionary<Color, ShaderMaterial> _beams = new();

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
            void Lens(Vector3 at,Vector3 size,Color tint,float angle=0)
                => Box(view,at,size,tint,angle).MaterialOverride = _lighting.Lens(tint);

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
                    Lens(foot+new Vector3(0,22,3),new(10,9,9),accent);
                    _lighting.Register(foot+new Vector3(0,23,33),accent,90,4.5f,.14f);
                    break;
                case Fixture.DeckStrip:
                    float slope = Mathf.Atan2(left-right,48);
                    var socket = new Vector3(foot.X,foot.Y-7,36);
                    batch.Part(socket,new(36,7,7),Ink,slope);
                    Lens(socket+Vector3.Back*4,new(28,3,2),accent,slope);
                    _lighting.Register(socket+Vector3.Back*14,accent,98,4.6f);
                    break;
                case Fixture.Crystal:
                    Part(0,4,0,29,14,18,metal,.12f);
                    for (int j=-1;j<=1;j++)
                    {
                        float h = j==0 ? 39 : 23;
                        var center = foot+new Vector3(j*9,7+h/2,1);
                        Hull(view,center,new(9,h,8),accent,-j*.38f);
                        Lens(center+new Vector3(-1,1,4),new(3,h*.77f,2),accent,-j*.38f);
                    }
                    _lighting.Register(foot+new Vector3(0,29,34),accent,127,5.8f,.1f);
                    break;
                case Fixture.Bloom:
                    for (int j=-1;j<=1;j++)
                    {
                        float h = j==0 ? 60 : 33+j*6;
                        Part(j*6,h/2-2,0,4,h+6,5,metal,-j*.36f);
                        Part(j*12,h-1,0,15,7,8,Ink);
                        for (int s=-1;s<=1;s+=2) Part(j*12+s*7,h+1,1,4,11,5,metal,-s*.66f);
                        Lens(foot+new Vector3(j*12,h+3,3),new(12,6,8),accent,.17f*j);
                    }
                    _lighting.Register(foot+new Vector3(0,41,35),accent,132,6.2f,.18f);
                    break;
                case Fixture.Lantern:
                    Part(0,14,0,17,36,17,metal);
                    Part(0,30,0,26,6,23,Ink);
                    Part(0,55,0,23,6,21,metal);
                    Part(0,60,0,13,5,12,Ink);
                    Part(0,41,8,21,2,2,metal);
                    for (int j=-1;j<=1;j+=2) Part(j*9,42,5,3,21,4,Ink);
                    Lens(foot+new Vector3(0,42,0),new(11,20,12),accent);
                    _lighting.Register(foot+new Vector3(0,42,36),accent,135,6.7f,.07f);
                    break;
            }
        }
    }
}
